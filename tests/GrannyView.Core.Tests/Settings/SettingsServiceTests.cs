using GrannyView.Core.Settings;

namespace GrannyView.Core.Tests.Settings;

public sealed class SettingsServiceTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "gv-set-" + Guid.NewGuid().ToString("N"));
    private string Json => Path.Combine(_dir, "settings.json");

    private SettingsService Service(string windowsLang = "he-IL") => new(Json, () => @"C:\Users\G\Pictures", () => windowsLang);

    [Fact]
    public void Load_NoFile_Defaults()
    {
        var s = Service().Load();
        Assert.Equal(@"C:\Users\G\Pictures", s.SyncFolder);
        Assert.Equal("he", s.Language);
        Assert.True(s.StartWithWindows);
        Assert.True(s.AutoOpenOnConnect);
        Assert.False(s.AutoSync);
        Assert.True(s.ShowSyncComplete);
    }

    [Fact]
    public void Load_WindowsEnglish_En() => Assert.Equal("en", Service("en-GB").Load().Language);

    [Fact]
    public void Load_WindowsFrench_He() => Assert.Equal("he", Service("fr-FR").Load().Language);

    [Fact]
    public void SaveLoad_RoundTrip()
    {
        var saved = new AppSettings(@"D:\Photos", "en", StartWithWindows: false, AutoOpenOnConnect: false, AutoSync: true, ShowSyncComplete: false);
        Service().Save(saved);
        Assert.Equal(saved, Service().Load());
    }

    [Fact]
    public void Load_CorruptJson_Defaults()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(Json, "{ not json");
        Assert.Equal(Service().Load(), Service().Load() with { });
        Assert.Equal(@"C:\Users\G\Pictures", Service().Load().SyncFolder);
    }

    public void Dispose()
    {
        try { Directory.Delete(_dir, true); } catch (IOException) { }
    }
}
