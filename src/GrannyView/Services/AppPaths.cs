namespace GrannyView.Services;

public static class AppPaths
{
    public static string DataFolder { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GrannyView");

    public static string HistoryDb => Path.Combine(DataFolder, "imports.db");

    public static string SettingsJson => Path.Combine(DataFolder, "settings.json");

    /// <summary>
    /// Temporary copies for the edit preview. The package's own temp folder is a real path that the
    /// Windows import service (which runs outside our process) can write to; %TEMP% may be redirected for MSIX apps.
    /// </summary>
    public static string PreviewFolder
    {
        get
        {
            try { return Path.Combine(Windows.Storage.ApplicationData.Current.TemporaryFolder.Path, "preview"); }
            catch (InvalidOperationException) { return Path.Combine(Path.GetTempPath(), "GrannyView", "preview"); }
        }
    }

    public static string Pictures => Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
}
