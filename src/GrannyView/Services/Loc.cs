using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace GrannyView.Services;

/// <summary>Attached property: <c>services:Loc.Key="App_Title"</c> fills Text/Content/Header from the resw files.</summary>
public static class Loc
{
    public static readonly DependencyProperty KeyProperty = DependencyProperty.RegisterAttached(
        "Key", typeof(string), typeof(Loc), new PropertyMetadata(null, OnKeyChanged));

    public static string GetKey(DependencyObject obj) => (string)obj.GetValue(KeyProperty);
    public static void SetKey(DependencyObject obj, string value) => obj.SetValue(KeyProperty, value);

    private static readonly List<WeakReference<DependencyObject>> Tracked = new();
    private static bool _subscribed;

    private static void OnKeyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is not string key) return;
        if (!_subscribed)
        {
            App.Current.Localization.LanguageChanged += (_, _) => RefreshAll();
            _subscribed = true;
        }
        Tracked.Add(new WeakReference<DependencyObject>(d));
        Apply(d, key);
    }

    /// <summary>Re-applies every live element's text after a language switch (cached pages included).</summary>
    private static void RefreshAll()
    {
        Tracked.RemoveAll(w => !w.TryGetTarget(out _));
        foreach (var w in Tracked)
            if (w.TryGetTarget(out var d) && GetKey(d) is { } key) Apply(d, key);
    }

    private static void Apply(DependencyObject d, string key)
    {
        var text = App.Current.Localization.Get(key);
        switch (d)
        {
            case TextBlock t: t.Text = text; break;
            case MenuFlyoutItem m: m.Text = text; break;
            case ToggleSwitch s: s.Header = text; break;
            case ContentControl c when c.Content is null or string: c.Content = text; break;
            case ContentControl c: ToolTipService.SetToolTip(c, text); break;
        }
        AutomationProperties.SetName(d, text);
    }
}
