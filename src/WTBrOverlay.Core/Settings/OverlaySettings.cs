using System.Text.Json;

namespace WTBrOverlay.Core.Settings;

public sealed class OverlaySettings
{
    public double Left { get; set; } = 60;
    public double Top { get; set; } = 60;
    public double Opacity { get; set; } = 1.0;
    public bool ShowWhenWaiting { get; set; } = true;
    public int PollIntervalMs { get; set; } = 1000;
    public string ApiBaseUrl { get; set; } = "http://127.0.0.1:8111";
    public bool EnableGameLog { get; set; } = true;
    public string? GameLogPath { get; set; }
    public List<string>? GameLogPatterns { get; set; }
    public double MonitorLeft { get; set; } = -1;
    public double MonitorTop { get; set; } = -1;
    public bool MonitorAutoPlace { get; set; } = true;
    public bool MonitorOnStartup { get; set; } = false;
}

public static class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
    };

    public static string SettingsDir =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WTBrOverlay");

    public static OverlaySettings Load()
    {
        try
        {
            var path = Path.Combine(SettingsDir, "settings.json");
            if (!File.Exists(path))
            {
                return new OverlaySettings();
            }

            return JsonSerializer.Deserialize<OverlaySettings>(File.ReadAllText(path), JsonOptions) ?? new OverlaySettings();
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
        {
            return new OverlaySettings();
        }
    }

    public static void Save(OverlaySettings settings)
    {
        try
        {
            Directory.CreateDirectory(SettingsDir);
            File.WriteAllText(
                Path.Combine(SettingsDir, "settings.json"),
                JsonSerializer.Serialize(settings, JsonOptions));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
    }

    /// <summary>
    /// brdb.json is looked up in %APPDATA%\WTBrOverlay first (user overrides),
    /// then next to the executable.
    /// </summary>
    public static string ResolveBrDbPath()
    {
        var userPath = Path.Combine(SettingsDir, "brdb.json");
        if (File.Exists(userPath))
        {
            return userPath;
        }

        return Path.Combine(AppContext.BaseDirectory, "brdb.json");
    }
}
