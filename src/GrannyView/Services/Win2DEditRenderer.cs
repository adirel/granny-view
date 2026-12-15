using GrannyView.Core.Editing;
using Microsoft.Graphics.Canvas;
using Windows.Foundation;
using Windows.Graphics.Imaging;
using Windows.Storage;
using Windows.Storage.Streams;

namespace GrannyView.Services;

/// <summary>Renders an edit at full resolution to JPEG (quality 92) and copies the main photo metadata.</summary>
public sealed class Win2DEditRenderer : IEditRenderer
{
    public async Task RenderAsync(string sourcePath, EditRecipe recipe, string outputPath, CancellationToken ct)
    {
        var loaded = await ImageLoader.LoadAsync(sourcePath, withMetadata: true);
        var device = CanvasDevice.GetSharedDevice();
        using var bitmap = CanvasBitmap.CreateFromSoftwareBitmap(device, loaded.Bitmap);
        var (image, size) = EditEffects.Build(bitmap, new Size(bitmap.SizeInPixels.Width, bitmap.SizeInPixels.Height), recipe);

        using var target = new CanvasRenderTarget(device, (float)size.Width, (float)size.Height, 96);
        using (var ds = target.CreateDrawingSession()) ds.DrawImage(image);
        var pixels = target.GetPixelBytes();
        ct.ThrowIfCancellationRequested();

        var metadata = loaded.Metadata;
        var folder = await StorageFolder.GetFolderFromPathAsync(Path.GetDirectoryName(outputPath)!);
        var file = await folder.CreateFileAsync(Path.GetFileName(outputPath), CreationCollisionOption.FailIfExists);
        using var output = await file.OpenAsync(FileAccessMode.ReadWrite);
        var options = new BitmapPropertySet { ["ImageQuality"] = new BitmapTypedValue(0.92f, Windows.Foundation.PropertyType.Single) };
        var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.JpegEncoderId, output, options);
        encoder.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied,
            target.SizeInPixels.Width, target.SizeInPixels.Height, 96, 96, pixels);
        if (metadata.Count > 0)
        {
            try { await encoder.BitmapProperties.SetPropertiesAsync(metadata); }
            catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException or ArgumentException) { /* image still saved */ }
        }
        await encoder.FlushAsync();
    }

}
