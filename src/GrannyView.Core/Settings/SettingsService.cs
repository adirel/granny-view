using System.Text.Json;

namespace GrannyView.Core.Settings;

/// <summary>Stores <see cref="AppSettings"/> as JSON. A missing or broken file gives the defaults.</summary>
public sealed class SettingsService
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    private readonly string _path;
    private readonly Func<string> _picturesFolder;
    private readonly Func<string> _windowsLanguageTag;

    public SettingsService(string jsonPath, Func<string> picturesFolder, Func<string> windowsLanguageTag)
    {
        _path = jsonPath;
        _picturesFolder = picturesFolder;
        _windowsLanguageTag = windowsLanguageTag;
    }

    public AppSettings Defaults() => new(
        SyncFolder: _picturesFolder(),
        Language: _windowsLanguageTag().StartsWith("en", StringComparison.OrdinalIgnoreCase) ? "en" : "he");

    public AppSettings Load()
    {
        try
        {
            if (!File.Exists(_path)) return Defaults();
            var loaded = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(_path), Json);
            if (loaded is null || string.IsNullOrWhiteSpace(loaded.SyncFolder)) return Defaults();
            return loaded with { Language = loaded.Language == "en" ? "en" : "he" };
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return Defaults();
        }
    }

    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path))!);
        var tmp = _path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(settings, Json));
        File.Move(tmp, _path, overwrite: true);
    }
}
