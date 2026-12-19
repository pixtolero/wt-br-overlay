using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using WTBrOverlay.App.Services;
using WTBrOverlay.App.ViewModels;
using WTBrOverlay.App.Windows;
using WTBrOverlay.Core.BattleRating;
using WTBrOverlay.Core.Logging;
using WTBrOverlay.Core.Models;
using WTBrOverlay.Core.Settings;
using WinForms = System.Windows.Forms;
namespace WTBrOverlay.App;

public partial class MainWindow : Window
{
    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TRANSPARENT = 0x20;
    private const int WS_EX_NOACTIVATE = 0x08000000;
    private const int WM_HOTKEY = 0x0312;
    private const uint MOD_ALT = 0x1;
    private const uint MOD_CONTROL = 0x2;
    private const uint VK_B = 0x42;
    private const uint VK_E = 0x45;
    private const int HotkeyToggle = 1;
    private const int HotkeyEdit = 2;

    [DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint uFlags);

    private static readonly IntPtr HwndTopmost = new(-1);
    private const uint SwpNoSize = 0x1;
    private const uint SwpNoMove = 0x2;
    private const uint SwpNoActivate = 0x10;

    private readonly OverlayViewModel _vm = new();
    private readonly OverlaySettings _settings;
    private BattlePoller? _poller;
    private WinForms.NotifyIcon? _tray;
    private HwndSource? _source;
    private BattleMonitorWindow? _monitor;
    private System.Windows.Threading.DispatcherTimer? _topmostTimer;
    private bool _editMode;
    private bool _overlayVisible = true;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = _vm;
        _settings = SettingsStore.Load();
        Left = _settings.Left;
        Top = _settings.Top;
        ClampToWorkArea();
        Log.Info($"Fenêtre créée ({Left:0},{Top:0})");
        Opacity = Math.Clamp(_settings.Opacity, 0.2, 1.0);
    }

    private void ClampToWorkArea()
    {
        // Use the whole virtual desktop: a monitor placed left of / above the
        // primary one has negative coordinates, which are perfectly valid.
        var vLeft = SystemParameters.VirtualScreenLeft;
        var vTop = SystemParameters.VirtualScreenTop;
        var vRight = vLeft + SystemParameters.VirtualScreenWidth;
        var vBottom = vTop + SystemParameters.VirtualScreenHeight;

        if (double.IsNaN(Left) || Left < vLeft || Left > vRight - 100)
        {
            Left = 60;
        }

        if (double.IsNaN(Top) || Top < vTop || Top > vBottom - 100)
        {
            Top = 60;
        }
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        Log.Info("Initialisation : hotkeys, tray, poller");
        _source = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
        _source?.AddHook(WndProc);
        RegisterHotkeys();
        ApplyClickThrough(true);
        StartTopmostKeepAlive();
        StartPoller();
        CreateTrayIcon();
        if (_settings.MonitorOnStartup && WinForms.Screen.AllScreens.Length > 1)
        {
            ShowMonitor();
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _settings.Left = Left;
        _settings.Top = Top;
        SettingsStore.Save(_settings);

        if (_poller is not null)
        {
            _poller.Updated -= OnSummaryUpdated;
            _poller.Dispose();
            _poller = null;
        }

        if (_source is not null)
        {
            _source.RemoveHook(WndProc);
            _source = null;
        }

        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd != IntPtr.Zero)
        {
            UnregisterHotKey(hwnd, HotkeyToggle);
            UnregisterHotKey(hwnd, HotkeyEdit);
        }

        if (_tray is not null)
        {
            _tray.Visible = false;
            _tray.Dispose();
            _tray = null;
        }

        _topmostTimer?.Stop();
        _topmostTimer = null;

        _monitor?.Close();
        Log.Info("Fermeture de l'application");
        base.OnClosed(e);
    }

    /// <summary>
    /// Fullscreen (borderless) games can demote foreign topmost windows;
    /// re-assert HWND_TOPMOST periodically so the overlay stays on top.
    /// </summary>
    private void StartTopmostKeepAlive()
    {
        _topmostTimer = new System.Windows.Threading.DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(2),
        };
        _topmostTimer.Tick += (_, _) => ReassertTopmost();
        _topmostTimer.Start();
    }

    private void ReassertTopmost()
    {
        if (!_overlayVisible)
        {
            return;
        }

        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero)
        {
            return;
        }

        SetWindowPos(hwnd, HwndTopmost, 0, 0, 0, 0, SwpNoSize | SwpNoMove | SwpNoActivate);
    }

    private void RegisterHotkeys()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        if (!RegisterHotKey(hwnd, HotkeyToggle, MOD_CONTROL | MOD_ALT, VK_B))
        {
            Log.Error($"Hotkey Ctrl+Alt+B indisponible (déjà utilisé ? code {Marshal.GetLastWin32Error()})");
        }

        if (!RegisterHotKey(hwnd, HotkeyEdit, MOD_CONTROL | MOD_ALT, VK_E))
        {
            Log.Error($"Hotkey Ctrl+Alt+E indisponible (déjà utilisé ? code {Marshal.GetLastWin32Error()})");
        }
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY)
        {
            switch (wParam.ToInt32())
            {
                case HotkeyToggle:
                    ToggleOverlay();
                    handled = true;
                    break;
                case HotkeyEdit:
                    ToggleEditMode();
                    handled = true;
                    break;
            }
        }

        return IntPtr.Zero;
    }

    private void ToggleOverlay()
    {
        _overlayVisible = !_overlayVisible;
        if (_overlayVisible)
        {
            Show();
        }
        else
        {
            Hide();
        }
    }

    private void ToggleEditMode()
    {
        _editMode = !_editMode;
        ApplyClickThrough(!_editMode);
        Panel.BorderBrush = new SolidColorBrush(_editMode
            ? System.Windows.Media.Color.FromArgb(0xFF, 0xD8, 0x8A, 0x2E)
            : System.Windows.Media.Color.FromArgb(0x26, 0xFF, 0xFF, 0xFF));
    }

    private void ApplyClickThrough(bool clickThrough)
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero)
        {
            return;
        }

        var ex = GetWindowLong(hwnd, GWL_EXSTYLE);
        if (clickThrough)
        {
            ex |= WS_EX_TRANSPARENT | WS_EX_NOACTIVATE;
        }
        else
        {
            ex &= ~WS_EX_TRANSPARENT;
        }

        SetWindowLong(hwnd, GWL_EXSTYLE, ex);
    }

    private void Panel_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (!_editMode)
        {
            return;
        }

        try
        {
            DragMove();
        }
        catch (InvalidOperationException)
        {
        }

        _settings.Left = Left;
        _settings.Top = Top;
        SettingsStore.Save(_settings);
    }

    private void StartPoller()
    {
        BrDatabase db;
        try
        {
            db = BrDatabase.LoadFromFile(SettingsStore.ResolveBrDbPath());
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            Log.Error("brdb.json illisible, base vide", e);
            db = new BrDatabase();
        }

        Log.Info($"Base BR : {db.Classes.Count} classes, {db.Vehicles.Count} véhicules ({SettingsStore.ResolveBrDbPath()})");
        _poller = new BattlePoller(db, _settings, GameLogLocator.Detect(_settings.GameLogPath));
        _poller.Updated += OnSummaryUpdated;
    }

    private void OnSummaryUpdated(BattleSummary summary)
    {
        // BeginInvoke (not Invoke): the poller thread must never block on the UI
        // thread, otherwise Dispose() on shutdown can stall waiting for it.
        Dispatcher.BeginInvoke(new Action(() =>
        {
            _vm.Update(summary);
            Opacity = summary.HasData || _settings.ShowWhenWaiting
                ? Math.Clamp(_settings.Opacity, 0.2, 1.0)
                : 0.15;
            _monitor?.Vm.Update(summary);
        }));
    }

    private void CreateTrayIcon()
    {
        var menu = new WinForms.ContextMenuStrip();
        menu.Items.Add("Afficher / masquer (Ctrl+Alt+B)", null, (_, _) => Dispatcher.Invoke(ToggleOverlay));
        menu.Items.Add("Mode déplacement (Ctrl+Alt+E)", null, (_, _) => Dispatcher.Invoke(ToggleEditMode));
        menu.Items.Add(new WinForms.ToolStripSeparator());
        menu.Items.Add("Moniteur 2e écran (BR en direct)", null, (_, _) => Dispatcher.Invoke(ShowMonitor));
        var autoOpen = new WinForms.ToolStripMenuItem("Ouvrir le moniteur au démarrage (si 2e écran)")
        {
            CheckOnClick = true,
            Checked = _settings.MonitorOnStartup,
        };
        autoOpen.Click += (_, _) =>
        {
            _settings.MonitorOnStartup = autoOpen.Checked;
            SettingsStore.Save(_settings);
        };
        menu.Items.Add(autoOpen);
        menu.Items.Add("Dump débogage (bureau)", null, (_, _) => Dispatcher.Invoke(DumpDebug));
        menu.Items.Add(new WinForms.ToolStripSeparator());
        menu.Items.Add("Quitter", null, (_, _) => Dispatcher.Invoke(Close));

        _tray = new WinForms.NotifyIcon
        {
            Icon = System.Drawing.SystemIcons.Application,
            Text = "WT BR Overlay",
            Visible = true,
            ContextMenuStrip = menu,
        };
        _tray.DoubleClick += (_, _) => Dispatcher.Invoke(ToggleOverlay);
    }

    private void ShowMonitor()
    {
        if (_monitor is null)
        {
            _monitor = new BattleMonitorWindow(_settings);
            _monitor.Vm.Update(_poller?.Latest ?? BattleSummary.Empty);
            _monitor.Closed += (_, _) => _monitor = null;
        }

        _monitor.Show();
        _monitor.Activate();
    }

    private void DumpDebug()
    {
        try
        {
            var dir = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            var raw = _poller?.LastRawJson;
            if (!string.IsNullOrEmpty(raw))
            {
                File.WriteAllText(Path.Combine(dir, "wtbr-dump-map_obj.json"), raw);
            }

            var samples = _poller?.GameLogSamples;
            if (samples is { Count: > 0 })
            {
                File.WriteAllLines(Path.Combine(dir, "wtbr-dump-gamelog.txt"), samples);
            }

            _tray?.ShowBalloonTip(2000, "WT BR Overlay", "Fichiers de débogage écrits sur le bureau.", WinForms.ToolTipIcon.Info);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
    }
}
