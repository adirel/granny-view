using System.Globalization;

namespace GrannyView.Core.History;

/// <summary>Identifies a photo across card inserts: file name + size + date taken (or last-write time).</summary>
public sealed record PhotoKey(string FileName, long SizeBytes, DateTime Timestamp)
{
    public string ToStorageString() =>
        string.Create(CultureInfo.InvariantCulture,
            $"{FileName.ToLowerInvariant()}|{SizeBytes}|{Timestamp:yyyyMMddHHmmss}");
}
