using GrannyView.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace GrannyView.Views;

/// <summary>Shown when the window is opened with no card connected.</summary>
public sealed partial class HomePage : Page
{
    public HomePage()
    {
        InitializeComponent();
        VersionText.Text = AppInfo.VersionText;
    }

    /// <summary>Shows a note under the hint, e.g. "No new photos on the card" (the tray message is easy to miss).</summary>
    public void ShowStatus(string text)
    {
        SetScanning(false);
        StatusText.Text = text;
        StatusDetail.Visibility = Visibility.Collapsed;
        StatusCard.Visibility = Visibility.Visible;
    }

    /// <summary>"Looking for photos on …" with a spinner, while a card is being scanned.</summary>
    public void ShowScanning(string text)
    {
        SetScanning(true);
        StatusText.Text = text;
        StatusDetail.Visibility = Visibility.Collapsed;
        StatusCard.Visibility = Visibility.Visible;
    }

    public void UpdateScanning(string detail)
    {
        StatusDetail.Text = detail;
        StatusDetail.Visibility = Visibility.Visible;
    }

    public void HideStatus()
    {
        SetScanning(false);
        StatusCard.Visibility = Visibility.Collapsed;
    }

    private void SetScanning(bool on)
    {
        ScanRing.IsActive = on;
        ScanRing.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnSettingsClick(object sender, RoutedEventArgs e) => App.Current.ShowSettings();
}
