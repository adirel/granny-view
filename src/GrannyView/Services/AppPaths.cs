namespace GrannyView.Services;

public static class AppPaths
{
    public static string DataFolder { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GrannyView");

    public static string HistoryDb => Path.Combine(DataFolder, "imports.db");

    public static string SettingsJson => Path.Combine(DataFolder, "settings.json");

    public static string Pictures => Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
}
