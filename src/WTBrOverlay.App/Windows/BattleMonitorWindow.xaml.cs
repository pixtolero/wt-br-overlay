using System.Windows;
using WTBrOverlay.App.ViewModels;
using WTBrOverlay.Core.Settings;
using WinForms = System.Windows.Forms;

namespace WTBrOverlay.App.Windows;

public partial class BattleMonitorWindow : Window
{
    private readonly OverlaySettings _settings;

    public BattleMonitorViewModel Vm { get; } = new();

    public BattleMonitorWindow(OverlaySettings settings)
    {
        InitializeComponent();
        _settings = settings;
        DataContext = Vm;
        PlaceOnScreen();
    }

    private void PlaceOnScreen()
    {
        var screens = WinForms.Screen.AllScreens;
        if (_settings.MonitorAutoPlace && screens.Length > 1)
        {
            var secondary = screens.First(s => !s.Primary);
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = secondary.WorkingArea.Left + 20;
            Top = secondary.WorkingArea.Top + 20;
            return;
        }

        if (_settings.MonitorLeft >= 0)
        {
            Left = _settings.MonitorLeft;
            Top = _settings.MonitorTop;
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _settings.MonitorLeft = Left;
        _settings.MonitorTop = Top;
        SettingsStore.Save(_settings);
        base.OnClosed(e);
    }
}
