using System.IO;

namespace WTBrOverlay.App.Services;

public static class GameLogLocator
{
    public static string? Detect(string? overridePath)
    {
        if (!string.IsNullOrWhiteSpace(overridePath))
        {
            return overridePath;
        }

        var pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
        var pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);

        string[] candidates =
        {
            Path.Combine(pf86, "Steam", "steamapps", "common", "War Thunder", "game.log"),
            Path.Combine(pf, "Steam", "steamapps", "common", "War Thunder", "game.log"),
            Path.Combine("C:\\Games", "War Thunder", "game.log"),
            Path.Combine(pf86, "War Thunder", "game.log"),
            Path.Combine(pf, "War Thunder", "game.log"),
        };

        return candidates.FirstOrDefault(File.Exists);
    }
}
