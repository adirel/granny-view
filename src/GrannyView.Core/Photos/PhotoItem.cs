using CommunityToolkit.Mvvm.ComponentModel;
using GrannyView.Core.Editing;
using GrannyView.Core.History;

namespace GrannyView.Core.Photos;

/// <summary>One photo found on a card or camera.</summary>
public sealed partial class PhotoItem : ObservableObject
{
    public PhotoItem(string id, string fileName, long sizeBytes, DateTime dateTaken, string sourceName)
    {
        Id = id;
        FileName = fileName;
        SizeBytes = sizeBytes;
        DateTaken = dateTaken;
        SourceName = sourceName;
    }

    /// <summary>Source-specific id (full path for a folder scan, item key for the import service).</summary>
    public string Id { get; }
    public string FileName { get; }
    public long SizeBytes { get; }
    public DateTime DateTaken { get; }
    public string SourceName { get; }

    [ObservableProperty]
    public partial bool IsSelected { get; set; } = true;

    [ObservableProperty]
    public partial EditRecipe? Edit { get; set; }

    /// <summary>How an edit is saved when the photo is synced ("Save" or "Save copy").</summary>
    [ObservableProperty]
    public partial EditSaveMode EditMode { get; set; } = EditSaveMode.Copy;

    public bool HasEdit => Edit is { IsIdentity: false };

    public bool IsJpeg => PhotoFormats.IsJpeg(FileName);

    public PhotoKey Key => new(FileName, SizeBytes, DateTaken);

    public override string ToString() => FileName;
}
