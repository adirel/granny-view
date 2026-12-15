namespace GrannyView.Core.Photos;

/// <summary>Which files count as photos (design §2: photos only, no videos).</summary>
public static class PhotoFormats
{
    private static readonly HashSet<string> Photo = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".heic", ".heif", ".png",
        ".cr2", ".cr3", ".nef", ".arw", ".dng", ".orf", ".rw2", ".raf",
    };

    private static readonly HashSet<string> Jpeg = new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg" };

    public static bool IsPhoto(string fileName) => Photo.Contains(Path.GetExtension(fileName));

    public static bool IsJpeg(string fileName) => Jpeg.Contains(Path.GetExtension(fileName));
}
