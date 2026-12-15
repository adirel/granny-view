namespace GrannyView.Core.Photos;

/// <summary>
/// Reads the small preview (about 160×120) a camera stores in a JPEG's Exif block. It sits in the first few
/// kilobytes of the file, so this is far faster than decoding a 20-megapixel photo for a grid tile.
/// </summary>
public static class ExifThumbnail
{
    /// <param name="Jpeg">The preview, itself a JPEG.</param>
    /// <param name="Orientation">The photo's Exif orientation (1 = upright; the preview is stored unrotated).</param>
    public sealed record Result(byte[] Jpeg, int Orientation);

    private const int MaxHeader = 256 * 1024;

    /// <summary>The preview, or null when there is none or the file is not what it claims. Never throws on bad data.</summary>
    public static Result? TryRead(Stream jpeg)
    {
        try
        {
            var head = new byte[MaxHeader];
            int n = 0, read;
            while (n < head.Length && (read = jpeg.Read(head, n, head.Length - n)) > 0) n += read;
            return Parse(head.AsSpan(0, n));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static Result? Parse(ReadOnlySpan<byte> b)
    {
        if (b.Length < 4 || b[0] != 0xFF || b[1] != 0xD8) return null;
        int pos = 2;
        while (pos + 4 <= b.Length && b[pos] == 0xFF)
        {
            byte marker = b[pos + 1];
            if (marker == 0xDA || marker == 0xD9) return null; // image data starts: no Exif block found
            int len = (b[pos + 2] << 8) | b[pos + 3];
            if (len < 2) return null;
            int data = pos + 4, end = pos + 2 + len;
            if (marker == 0xE1 && end <= b.Length && len >= 8 && b.Slice(data, 6).SequenceEqual("Exif\0\0"u8))
                return ParseTiff(b[(data + 6)..end]);
            pos = end;
        }
        return null;
    }

    private static Result? ParseTiff(ReadOnlySpan<byte> t)
    {
        if (t.Length < 8) return null;
        bool big = t[0] == (byte)'M' && t[1] == (byte)'M';
        if (!big && !(t[0] == (byte)'I' && t[1] == (byte)'I')) return null;

        int U16(ReadOnlySpan<byte> s, int at) => big ? (s[at] << 8) | s[at + 1] : s[at] | (s[at + 1] << 8);
        long U32(ReadOnlySpan<byte> s, int at) => big
            ? ((long)s[at] << 24) | ((long)s[at + 1] << 16) | ((long)s[at + 2] << 8) | s[at + 3]
            : s[at] | ((long)s[at + 1] << 8) | ((long)s[at + 2] << 16) | ((long)s[at + 3] << 24);

        long ifd0 = U32(t, 4);
        if (ifd0 + 2 > t.Length) return null;
        int count0 = U16(t, (int)ifd0);
        int orientation = 1;
        for (int i = 0; i < count0; i++)
        {
            int e = (int)ifd0 + 2 + i * 12;
            if (e + 12 > t.Length) return null;
            if (U16(t, e) == 0x0112) orientation = U16(t, e + 8);
        }
        int nextAt = (int)ifd0 + 2 + count0 * 12;
        if (nextAt + 4 > t.Length) return null;
        long ifd1 = U32(t, nextAt);
        if (ifd1 == 0 || ifd1 + 2 > t.Length) return null;

        long offset = -1, length = -1;
        int count1 = U16(t, (int)ifd1);
        for (int i = 0; i < count1; i++)
        {
            int e = (int)ifd1 + 2 + i * 12;
            if (e + 12 > t.Length) return null;
            int tag = U16(t, e), type = U16(t, e + 2);
            long value = type == 3 ? U16(t, e + 8) : U32(t, e + 8);
            if (tag == 0x0201) offset = value;
            else if (tag == 0x0202) length = value;
        }
        if (offset <= 0 || length < 4 || offset + length > t.Length) return null;
        var preview = t.Slice((int)offset, (int)length);
        if (preview[0] != 0xFF || preview[1] != 0xD8) return null;
        return new Result(preview.ToArray(), orientation is >= 1 and <= 8 ? orientation : 1);
    }
}
