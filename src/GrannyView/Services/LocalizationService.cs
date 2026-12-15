using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.Windows.ApplicationModel.Resources;

namespace GrannyView.Services;

/// <summary>
/// Hebrew/English strings from Strings/*/Resources.resw, with runtime switching (design §6.8).
/// </summary>
public sealed class LocalizationService
{
    private readonly ResourceManager _manager = new();
    private ResourceContext _context;
    private ResourceMap _map;

    public LocalizationService()
    {
        _context = _manager.CreateResourceContext();
        _map = _manager.MainResourceMap.GetSubtree("Resources");
    }

    /// <summary>"he" or "en".</summary>
    public string Language { get; private set; } = "he";

    public CultureInfo Culture => CultureInfo.GetCultureInfo(Language == "he" ? "he-IL" : "en-US");

    public FlowDirection FlowDirection => Language == "he" ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

    public event EventHandler? LanguageChanged;

    public void Apply(string language)
    {
        Language = language == "en" ? "en" : "he";
        var tag = Language == "he" ? "he-IL" : "en-US";
        try { Windows.Globalization.ApplicationLanguages.PrimaryLanguageOverride = tag; }
        catch (Exception) { /* not packaged: the resource context below is enough */ }
        _context = _manager.CreateResourceContext();
        _context.QualifierValues["Language"] = tag;
        CultureInfo.CurrentUICulture = Culture;
        LanguageChanged?.Invoke(this, EventArgs.Empty);
    }

    public string Get(string key)
    {
        try { return _map.GetValue(key, _context).ValueAsString; }
        catch (Exception) { return key; }
    }

    public string Format(string key, params object[] args) => string.Format(Culture, Get(key), args);
}
