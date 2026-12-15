namespace GrannyView.Services;

/// <summary>The installed version, shown at the bottom of the home and settings screens.</summary>
public static class AppInfo
{
    /// <summary>"0.1.4" from the package version (the last part, always 0, is left out).</summary>
    public static string Version
    {
        get
        {
            try
            {
                var v = Windows.ApplicationModel.Package.Current.Id.Version;
                return $"{v.Major}.{v.Minor}.{v.Build}";
            }
            catch (InvalidOperationException)
            {
                // Not packaged (e.g. a developer run): use the assembly version instead.
                var v = typeof(AppInfo).Assembly.GetName().Version;
                return v is null ? "?" : $"{v.Major}.{v.Minor}.{v.Build}";
            }
        }
    }

    /// <summary>"Version 0.1.4" / "גרסה 0.1.4" in the current language.</summary>
    public static string VersionText => App.Current.Localization.Format("App_Version", Version);
}
