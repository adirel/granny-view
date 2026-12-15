using Microsoft.UI.Xaml;

namespace GrannyView.Views;

/// <summary>Small helpers used from x:Bind in templates.</summary>
public static class UiFormat
{
    public static double SelectedOpacity(bool selected) => selected ? 1.0 : 0.5;

    public static Visibility VisibleIf(bool value) => value ? Visibility.Visible : Visibility.Collapsed;

    public static Visibility CollapsedIf(bool value) => value ? Visibility.Collapsed : Visibility.Visible;

    public static Thickness SelectedBorder(bool selected) => new(selected ? 4 : 0);

    /// <summary>"3 of 12 selected" next to a day header.</summary>
    public static string DayCount(int selected, int total) =>
        App.Current.Localization.Format("Grid_DaySelected", selected, total);

    public static string DayHeader(DateOnly day)
    {
        var loc = App.Current.Localization;
        return day.ToDateTime(TimeOnly.MinValue).ToString("dddd, d MMMM yyyy", loc.Culture);
    }
}
