using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace GrannyView.Views;

/// <summary>Shown when the window is opened with no card connected.</summary>
public sealed partial class HomePage : Page
{
    public HomePage() => InitializeComponent();

    private void OnSettingsClick(object sender, RoutedEventArgs e) => App.Current.ShowSettings();
}
