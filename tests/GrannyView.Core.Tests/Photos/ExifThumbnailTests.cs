using GrannyView.Core.Photos;

namespace GrannyView.Core.Tests.Photos;

/// <summary>Reading the small preview a camera stores inside each JPEG.</summary>
public class ExifThumbnailTests
{
    private static readonly byte[] Preview = [0xFF, 0xD8, 0xFF, 0xDB, 1, 2, 3, 4, 5, 0xFF, 0xD9];

    /// <summary>A minimal JPEG: SOI, an APP1 Exif segment (IFD0 with an optional orientation, IFD1 pointing at the preview), then a fake image.</summary>
    private static byte[] Jpeg(bool bigEndian = false, ushort? orientation = null, byte[]? preview = null)
    {
        preview ??= Preview;
        var tiff = new List<byte>();
        void U16(int v) { var b = BitConverter.GetBytes((ushort)v); if (BitConverter.IsLittleEndian == bigEndian) Array.Reverse(b); tiff.AddRange(b); }
        void U32(int v) { var b = BitConverter.GetBytes((uint)v); if (BitConverter.IsLittleEndian == bigEndian) Array.Reverse(b); tiff.AddRange(b); }

        tiff.AddRange(bigEndian ? "MM"u8.ToArray() : "II"u8.ToArray());
        U16(42); U32(8);
        int ifd0Entries = orientation is null ? 0 : 1;
        int ifd1 = 8 + 2 + ifd0Entries * 12 + 4;
        U16(ifd0Entries);
        if (orientation is not null) { U16(0x0112); U16(3); U32(1); U16(orientation.Value); U16(0); }
        U32(ifd1);
        int data = ifd1 + 2 + 2 * 12 + 4;
        U16(2);
        U16(0x0201); U16(4); U32(1); U32(data);
        U16(0x0202); U16(4); U32(1); U32(preview.Length);
        U32(0);
        tiff.AddRange(preview);

        var app1 = new List<byte>("Exif\0\0"u8.ToArray());
        app1.AddRange(tiff);
        var jpeg = new List<byte> { 0xFF, 0xD8, 0xFF, 0xE1, (byte)((app1.Count + 2) >> 8), (byte)((app1.Count + 2) & 0xFF) };
        jpeg.AddRange(app1);
        jpeg.AddRange(new byte[] { 0xFF, 0xDA, 0, 2, 9, 9, 9, 0xFF, 0xD9 });
        return [.. jpeg];
    }

    private static ExifThumbnail.Result? Read(byte[] bytes) => ExifThumbnail.TryRead(new MemoryStream(bytes));

    [Fact]
    public void LittleEndian_PreviewIsFound()
    {
        var r = Read(Jpeg());
        Assert.NotNull(r);
        Assert.Equal(Preview, r!.Jpeg);
        Assert.Equal(1, r.Orientation);
    }

    [Fact]
    public void BigEndian_PreviewIsFound() => Assert.Equal(Preview, Read(Jpeg(bigEndian: true))!.Jpeg);

    [Fact]
    public void Orientation_IsReported() => Assert.Equal(6, Read(Jpeg(orientation: 6))!.Orientation);

    [Fact]
    public void NoExif_IsNull() => Assert.Null(Read([0xFF, 0xD8, 0xFF, 0xDA, 0, 2, 0xFF, 0xD9]));

    [Fact]
    public void NotAJpeg_IsNull() => Assert.Null(Read("hello world"u8.ToArray()));

    [Fact]
    public void PreviewPointingPastTheEnd_IsNull()
    {
        var bytes = Jpeg();
        Assert.Null(Read(bytes[..^20]));
    }

    [Fact]
    public void PreviewThatIsNotAJpeg_IsNull() => Assert.Null(Read(Jpeg(preview: [1, 2, 3, 4])));

    [Fact]
    public void RealCameraFile_DoesNotThrow()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "exif_2024-07-01.jpg");
        using var s = File.OpenRead(path);
        _ = ExifThumbnail.TryRead(s); // may or may not carry a preview; must never throw
    }
}
