using GrannyView.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;
using Windows.Storage.Pickers;
using Windows.System;

namespace GrannyView.Views;

/// <summary>The ⚙ screen (design §6.7). Every change is saved at once.</summary>
public sealed partial class SettingsPage : Page
{
    private bool _loading;

    public SettingsPage()
    {
        InitializeComponent();
        VersionText.Text = AppInfo.VersionText;
    }

    protected override async void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        _loading = true;
        var s = App.Current.Settings;
        FolderText.Text = s.SyncFolder;
        Hebrew.IsChecked = s.Language == "he";
        English.IsChecked = s.Language == "en";
        AutoOpen.IsOn = s.AutoOpenOnConnect;
        AutoSync.IsOn = s.AutoSync;
        ShowDone.IsOn = s.ShowSyncComplete;
        StartWithWindows.IsOn = s.StartWithWindows;
        try { StartWithWindows.IsOn = await App.Current.Startup.IsEnabledAsync(); }
        catch (Exception ex) when (ex is InvalidOperationException or System.Runtime.InteropServices.COMException) { }
        _loading = false;
    }

    private async void OnBrowse(object sender, RoutedEventArgs e)
    {
        var picker = new FolderPicker { SuggestedStartLocation = PickerLocationId.PicturesLibrary };
        picker.FileTypeFilter.Add("*");
        WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(App.Current.EnsureWindow()));
        var folder = await picker.PickSingleFolderAsync();
        if (folder is null) return;
        App.Current.UpdateSettings(App.Current.Settings with { SyncFolder = folder.Path });
        FolderText.Text = folder.Path;
    }

    private void OnLanguageChecked(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        var language = English.IsChecked == true ? "en" : "he";
        if (language != App.Current.Settings.Language)
            App.Current.UpdateSettings(App.Current.Settings with { Language = language });
    }

    private async void OnToggled(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        var app = App.Current;
        app.UpdateSettings(app.Settings with
        {
            StartWithWindows = StartWithWindows.IsOn,
            AutoOpenOnConnect = AutoOpen.IsOn,
            AutoSync = AutoSync.IsOn,
            ShowSyncComplete = ShowDone.IsOn,
        });
        if (ReferenceEquals(sender, StartWithWindows))
        {
            try { await app.Startup.SetEnabledAsync(StartWithWindows.IsOn); }
            catch (Exception ex) when (ex is InvalidOperationException or System.Runtime.InteropServices.COMException) { CrashLog.Write(ex); }
        }
    }

    private async void OnForget(object sender, RoutedEventArgs e)
    {
        var loc = App.Current.Localization;
        var dialog = new ContentDialog
        {
            XamlRoot = XamlRoot,
            FlowDirection = loc.FlowDirection,
            Title = loc.Get("Settings_ForgetHistory"),
            Content = loc.Get("Settings_ForgetConfirm"),
            PrimaryButtonText = loc.Get("Dialog_Yes"),
            CloseButtonText = loc.Get("Dialog_No"),
            DefaultButton = ContentDialogButton.Close,
        };
        if (await dialog.ShowAsync() == ContentDialogResult.Primary) App.Current.History.Clear();
    }

    private void OnBack(object sender, RoutedEventArgs e) => App.Current.CloseSettings();

    private void OnKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Escape) { App.Current.CloseSettings(); e.Handled = true; }
    }
}
