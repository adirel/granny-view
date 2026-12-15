using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace GrannyView.Views;

/// <summary>Shown when the window is opened with no card connected.</summary>
public sealed partial class HomePage : Page
{
    public HomePage() => InitializeComponent();

    /// <summary>Shows a note under the hint, e.g. "No new photos on the card" (the tray message is easy to miss).</summary>
    public void ShowStatus(string text)
    {
        StatusText.Text = text;
        StatusCard.Visibility = Visibility.Visible;
    }

    private void OnSettingsClick(object sender, RoutedEventArgs e) => App.Current.ShowSettings();
}
