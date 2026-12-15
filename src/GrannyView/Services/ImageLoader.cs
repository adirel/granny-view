using Windows.Graphics.Imaging;
using Windows.Storage;

namespace GrannyView.Services;

/// <summary>Decodes a photo upright (EXIF orientation applied), optionally downscaled.</summary>
public static class ImageLoader
{
    public sealed record Loaded(SoftwareBitmap Bitmap, BitmapDecoder Decoder);

    public static async Task<Loaded> LoadAsync(string path, uint? maxLongEdge = null)
    {
        var file = await StorageFile.GetFileFromPathAsync(path);
        using var stream = await file.OpenReadAsync();
        var decoder = await BitmapDecoder.CreateAsync(stream);

        var transform = new BitmapTransform { InterpolationMode = BitmapInterpolationMode.Fant };
        var w = decoder.OrientedPixelWidth;
        var h = decoder.OrientedPixelHeight;
        if (maxLongEdge is uint max && Math.Max(w, h) > max)
        {
            var scale = (double)max / Math.Max(w, h);
            // ScaledWidth/Height apply before orientation, so scale the raw (un-rotated) size.
            transform.ScaledWidth = (uint)Math.Max(1, Math.Round(decoder.PixelWidth * scale));
            transform.ScaledHeight = (uint)Math.Max(1, Math.Round(decoder.PixelHeight * scale));
        }

        var bitmap = await decoder.GetSoftwareBitmapAsync(
            BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied, transform,
            ExifOrientationMode.RespectExifOrientation, ColorManagementMode.ColorManageToSRgb);
        return new Loaded(bitmap, decoder);
    }
}
