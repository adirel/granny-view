using GrannyView.Core.Editing;
using GrannyView.Core.Photos;
using GrannyView.Core.Sync;
using GrannyView.Services;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.UI.Xaml;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;
using Windows.Foundation;
using Windows.System;

namespace GrannyView.Views;

/// <summary>Basic edits with a live preview: Discard / Save copy / Save (design §6.5). The card is never changed.</summary>
public sealed partial class EditPage : Page
{
    public sealed record Args(ImportSession Session, PhotoItem Photo);

    private const uint PreviewLongEdge = 2000;
    private Args? _args;
    private EditRecipe _recipe = new();
    private CanvasBitmap? _bitmap;
    private bool _loadingSliders;

    public EditPage() => InitializeComponent();

    protected override async void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        _args = (Args)e.Parameter;
        Tag = _args;
        var photo = _args.Photo;
        FileNameText.Text = photo.FileName;
        SaveButton.Visibility = EditOutputs.AllowedModes(photo.FileName).Contains(EditSaveMode.Replace)
            ? Visibility.Visible : Visibility.Collapsed;
        _recipe = photo.Edit ?? new EditRecipe();
        LoadSliders();
        await LoadPreviewAsync();
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        _bitmap?.Dispose();
        _bitmap = null;
        Preview.RemoveFromVisualTree();
        base.OnNavigatedFrom(e);
    }

    private async Task LoadPreviewAsync()
    {
        try
        {
            var path = await GetReadablePathAsync(_args!);
            var loaded = await ImageLoader.LoadAsync(path, PreviewLongEdge);
            // The shared device is the one CanvasControl draws with, and it exists before the control loads.
            _bitmap = CanvasBitmap.CreateFromSoftwareBitmap(CanvasDevice.GetSharedDevice(), loaded.Bitmap);
            Preview.Invalidate();
        }
        catch (Exception ex)
        {
            CrashLog.Write(ex);
            DetectionLog.Note($"edit preview failed for {_args?.Photo.FileName}: {ex.GetType().Name}: {ex.Message}");
            LoadFailedText.Visibility = Visibility.Visible;
        }
        finally
        {
            LoadingRing.IsActive = false;
            LoadingRing.Visibility = Visibility.Collapsed;
        }
    }

    /// <summary>
    /// A path the photo can be decoded from. Photos on a card with a drive letter are read in place
    /// (read only); photos on a camera are first copied into a private temp folder.
    /// </summary>
    private static async Task<string> GetReadablePathAsync(Args args)
    {
        if (Path.IsPathRooted(args.Photo.Id) && File.Exists(args.Photo.Id)) return args.Photo.Id;
        var folder = Path.Combine(AppPaths.PreviewFolder, Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(folder);
        string? path = null;
        await args.Session.Source.ImportAsync([args.Photo], folder,
            new InlineProgress(f => path = f.DestinationPath), CancellationToken.None);
        return path ?? throw new IOException("The photo could not be read.");
    }

    private void OnDraw(CanvasControl sender, CanvasDrawEventArgs args)
    {
        if (_bitmap is null) return;
        var size = new Size(_bitmap.SizeInPixels.Width, _bitmap.SizeInPixels.Height);
        var (image, outSize) = EditEffects.Build(_bitmap, size, _recipe);

        var scale = Math.Min(sender.ActualWidth / outSize.Width, sender.ActualHeight / outSize.Height);
        var w = outSize.Width * scale;
        var h = outSize.Height * scale;
        var dest = new Rect((sender.ActualWidth - w) / 2, (sender.ActualHeight - h) / 2, w, h);
        args.DrawingSession.DrawImage(image, dest, new Rect(0, 0, outSize.Width, outSize.Height));
    }

    private void LoadSliders()
    {
        _loadingSliders = true;
        Brightness.Value = _recipe.Brightness * 100;
        Contrast.Value = _recipe.Contrast * 100;
        Saturation.Value = _recipe.Saturation * 100;
        Warmth.Value = _recipe.Warmth * 100;
        Exposure.Value = _recipe.Exposure * 100;
        _loadingSliders = false;
    }

    private void OnSliderChanged(object sender, RangeBaseValueChangedEventArgs e)
    {
        if (_loadingSliders) return;
        _recipe = _recipe with
        {
            Brightness = Brightness.Value / 100,
            Contrast = Contrast.Value / 100,
            Saturation = Saturation.Value / 100,
            Warmth = Warmth.Value / 100,
            Exposure = Exposure.Value / 100,
        };
        Preview.Invalidate();
    }

    private void OnSliderDoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
    {
        if (sender is Slider s) s.Value = 0;
    }

    private void OnRotateLeft(object sender, RoutedEventArgs e) { _recipe = _recipe.RotateLeft(); Preview.Invalidate(); }

    private void OnRotateRight(object sender, RoutedEventArgs e) { _recipe = _recipe.RotateRight(); Preview.Invalidate(); }

    private void OnReset(object sender, RoutedEventArgs e)
    {
        _recipe = new EditRecipe();
        LoadSliders();
        Preview.Invalidate();
    }

    private void OnSave(object sender, RoutedEventArgs e) => Close(EditSaveMode.Replace);

    private void OnSaveCopy(object sender, RoutedEventArgs e) => Close(EditSaveMode.Copy);

    private void OnDiscard(object sender, RoutedEventArgs e) => Close(null);

    private void OnKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Escape) { Close(null); e.Handled = true; }
    }

    private void Close(EditSaveMode? mode)
    {
        if (_args is null) return;
        if (mode is EditSaveMode m)
        {
            _args.Photo.EditMode = m;
            _args.Photo.Edit = _recipe.IsIdentity ? null : _recipe;
        }
        App.Current.CloseEditor(_args.Session);
    }

    private sealed class InlineProgress(Action<ImportedFile> report) : IProgress<ImportedFile>
    {
        public void Report(ImportedFile value) => report(value);
    }
}
