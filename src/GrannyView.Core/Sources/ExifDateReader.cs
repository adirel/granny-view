using System.Globalization;
using MetadataExtractor;
using MetadataExtractor.Formats.Exif;

namespace GrannyView.Core.Sources;

/// <summary>Reads the EXIF "date taken" (DateTimeOriginal). Returns null for missing or broken metadata.</summary>
public static class ExifDateReader
{
    public static DateTime? TryRead(string path)
    {
        try
        {
            var sub = ImageMetadataReader.ReadMetadata(path).OfType<ExifSubIfdDirectory>().FirstOrDefault();
            var raw = sub?.GetDescription(ExifDirectoryBase.TagDateTimeOriginal);
            return raw is not null && DateTime.TryParseExact(raw, "yyyy:MM:dd HH:mm:ss",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var taken) ? taken : null;
        }
        catch (Exception ex) when (ex is ImageProcessingException or IOException or MetadataException or ArgumentException)
        {
            return null;
        }
    }
}
