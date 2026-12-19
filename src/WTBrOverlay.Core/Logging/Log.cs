namespace WTBrOverlay.Core.Logging;

public static class Log
{
    private static readonly object Gate = new();

    public static string FilePath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "WTBrOverlay",
        "log.txt");

    public static void Info(string message) => Write("INFO", message);

    public static void Error(string message, Exception? exception = null) =>
        Write("ERREUR", exception is null ? message : $"{message} :: {exception}");

    private const long MaxBytes = 1_000_000;

    /// <summary>Keeps the log bounded: log.txt is moved to log.old.txt past 1 MB.</summary>
    private static void Rotate()
    {
        var info = new FileInfo(FilePath);
        if (!info.Exists || info.Length < MaxBytes)
        {
            return;
        }

        File.Move(FilePath, Path.ChangeExtension(FilePath, ".old.txt"), overwrite: true);
    }

    private static void Write(string level, string message)
    {
        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
                Rotate();
                File.AppendAllText(
                    FilePath,
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{level}] {message}{Environment.NewLine}");
            }
        }
        catch
        {
        }
    }
}
