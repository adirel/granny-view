using System.Globalization;

namespace GrannyView.Core.History;

/// <summary>
/// Identifies a photo across card inserts. Stored as file name + size: the date is kept for display but
/// left out of the key, because the import service and the folder scan report dates differently and
/// file times shift with daylight saving.
/// </summary>
public sealed record PhotoKey(string FileName, long SizeBytes, DateTime Timestamp)
{
    public string ToStorageString() =>
        string.Create(CultureInfo.InvariantCulture, $"{FileName.ToLowerInvariant()}|{SizeBytes}");
}
