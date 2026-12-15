namespace GrannyView.Services;

/// <summary>
/// A short log of card/camera detection (what was plugged in, what was found), next to crash.log.
/// Kept under 256 KB; used to understand "the card was not noticed" reports.
/// </summary>
public static class DetectionLog
{
    private const long MaxBytes = 256 * 1024;
    private static readonly Lock Gate = new();

    public static string FilePath { get; } = Path.Combine(AppPaths.DataFolder, "detection.log");

    public static void Note(string message)
    {
        lock (Gate)
        {
            try
            {
                Directory.CreateDirectory(AppPaths.DataFolder);
                if (File.Exists(FilePath) && new FileInfo(FilePath).Length > MaxBytes) File.Delete(FilePath);
                File.AppendAllText(FilePath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}{Environment.NewLine}");
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
