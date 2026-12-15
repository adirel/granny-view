using System.ComponentModel;
using GrannyView.Core.Photos;
using GrannyView.Core.Text;
using GrannyView.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Navigation;
using Windows.System;

namespace GrannyView.Views;

/// <summary>The main screen: new photos in a grid, all selected, and the big Sync button (design §6.3).</summary>
public sealed partial class PhotoGridPage : Page
{
    private const int ThumbnailWidth = 200;
    private ImportSession? _session;

    public PhotoGridPage() => InitializeComponent();

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        _session = (ImportSession)e.Parameter;
        Tag = _session;
        SourceText.Text = _session.Source.DisplayName;
        GroupedPhotos.Source = null; // re-create day headers (they follow the language)
        GroupedPhotos.Source = _session.Catalog.Groups;
        _session.Catalog.PropertyChanged += OnCatalogChanged;
        UpdateSyncButton();
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        if (_session is not null) _session.Catalog.PropertyChanged -= OnCatalogChanged;
        base.OnNavigatedFrom(e);
    }

    private void OnCatalogChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PhotoCatalog.SelectedCount)) UpdateSyncButton();
    }

    private void UpdateSyncButton()
    {
        var n = _session?.Catalog.SelectedCount ?? 0;
        var text = App.Current.Localization.Format(PluralRules.SyncButtonKey(n), n);
        SyncText.Text = text;
        SyncButton.IsEnabled = n > 0;
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(SyncButton, text);
    }

    private void OnItemClick(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is PhotoItem p) p.IsSelected = !p.IsSelected;
    }

    private void OnGridKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (FocusManager.GetFocusedElement(XamlRoot) is not GridViewItem { Content: PhotoItem photo }) return;
        if (e.Key == VirtualKey.Space) { photo.IsSelected = !photo.IsSelected; e.Handled = true; }
        else if (e.Key == VirtualKey.Enter) { OpenEditor(photo); e.Handled = true; }
    }

    private void OnMenuSelect(object sender, RoutedEventArgs e) => WithPhoto(sender, p => p.IsSelected = true);

    private void OnMenuUnselect(object sender, RoutedEventArgs e) => WithPhoto(sender, p => p.IsSelected = false);

    private void OnMenuEdit(object sender, RoutedEventArgs e) => WithPhoto(sender, OpenEditor);

    private static void WithPhoto(object sender, Action<PhotoItem> action)
    {
        if (sender is FrameworkElement { Tag: PhotoItem p }) action(p);
    }

    private void OpenEditor(PhotoItem photo)
    {
        if (_session is not null) App.Current.OpenEditor(_session, photo);
    }

    private void OnSelectAll(object sender, RoutedEventArgs e) => _session?.Catalog.SelectAll();

    private void OnUnselectAll(object sender, RoutedEventArgs e) => _session?.Catalog.UnselectAll();

    private void OnSyncClick(object sender, RoutedEventArgs e)
    {
        if (_session is not null) App.Current.StartSync(_session);
    }

    private void OnSettingsClick(object sender, RoutedEventArgs e) => App.Current.ShowSettings();

    // Thumbnails load lazily, only for tiles on screen.
    private void OnContainerContentChanging(ListViewBase sender, ContainerContentChangingEventArgs args)
    {
        if (args.ItemContainer.ContentTemplateRoot is not Grid root || root.FindName("Thumb") is not Image thumb) return;
        if (args.InRecycleQueue) { thumb.Source = null; return; }
        if (args.Item is not PhotoItem photo || _session is null) return;

        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(args.ItemContainer,
            $"{photo.FileName}, {photo.DateTaken.ToString("g", App.Current.Localization.Culture)}");

        if (_session.Thumbnails.TryGetValue(photo.Id, out var cached)) { thumb.Source = cached; return; }
        thumb.Source = null;
        var container = args.ItemContainer;
        args.RegisterUpdateCallback(1, (_, _) => _ = ShowThumbnailAsync(container, thumb, photo));
    }

    /// <summary>
    /// Loads a tile's thumbnail. The grid's event arguments are valid only during its callback, so after
    /// the await the tile is checked through its container; and nothing here may throw, because an error
    /// in a grid callback closes the app without reaching the crash log.
    /// </summary>
    private async Task ShowThumbnailAsync(Microsoft.UI.Xaml.Controls.Primitives.SelectorItem container, Image thumb, PhotoItem photo)
    {
        try
        {
            var image = await LoadThumbnailAsync(photo);
            if (image is not null && ReferenceEquals(container.Content, photo)) thumb.Source = image;
        }
        catch (Exception ex)
        {
            CrashLog.Write(ex);
        }
    }

    private int _thumbFailures;

    private async Task<BitmapImage?> LoadThumbnailAsync(PhotoItem photo)
    {
        if (_session is null) return null;
        if (_session.Thumbnails.TryGetValue(photo.Id, out var cached)) return cached;
        try
        {
            var stream = await _session.Source.GetThumbnailAsync(photo, CancellationToken.None);
            if (stream is null) return null;
            // The stream is left open: the image may decode it after this method returns.
            var image = new BitmapImage { DecodePixelWidth = ThumbnailWidth, DecodePixelType = DecodePixelType.Logical };
            image.ImageFailed += (_, e) => NoteThumbFailure(photo, e.ErrorMessage);
            await image.SetSourceAsync(stream);
            _session.Thumbnails[photo.Id] = image;
            return image;
        }
        catch (Exception ex)
        {
            NoteThumbFailure(photo, $"{ex.GetType().Name}: {ex.Message}");
            return null;
        }
    }

    /// <summary>Logs the first few thumbnail failures, so a blank grid can be diagnosed from detection.log.</summary>
    private void NoteThumbFailure(PhotoItem photo, string reason)
    {
        if (++_thumbFailures <= 5) DetectionLog.Note($"thumbnail failed for {photo.FileName}: {reason}");
    }
}
