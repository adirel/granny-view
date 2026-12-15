using Windows.Graphics.Imaging;
using Windows.Storage;

namespace GrannyView.Services;

/// <summary>Decodes a photo upright (EXIF orientation applied), optionally downscaled.</summary>
public static class ImageLoader
{
    public sealed record Loaded(SoftwareBitmap Bitmap, BitmapPropertySet Metadata);

    private static readonly string[] MetadataKeys =
    [
        "System.Photo.DateTaken", "System.Photo.CameraManufacturer", "System.Photo.CameraModel",
        "System.Photo.FNumber", "System.Photo.ExposureTime", "System.Photo.ISOSpeed", "System.Photo.FocalLength",
        "System.GPS.Latitude", "System.GPS.LatitudeRef", "System.GPS.Longitude", "System.GPS.LongitudeRef",
    ];

    public static async Task<Loaded> LoadAsync(string path, uint? maxLongEdge = null, bool withMetadata = false)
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
        var metadata = withMetadata ? await ReadMetadataAsync(decoder) : new BitmapPropertySet();
        return new Loaded(bitmap, metadata);
    }

    private static async Task<BitmapPropertySet> ReadMetadataAsync(BitmapDecoder decoder)
    {
        var result = new BitmapPropertySet();
        foreach (var key in MetadataKeys)
        {
            try
            {
                var found = await decoder.BitmapProperties.GetPropertiesAsync([key]);
                if (found.TryGetValue(key, out var value)) result[key] = value;
            }
            catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException or ArgumentException or NotSupportedException) { }
        }
        return result;
    }
}
