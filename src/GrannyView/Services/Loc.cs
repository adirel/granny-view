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

    private static void OnKeyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is not string key) return;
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
