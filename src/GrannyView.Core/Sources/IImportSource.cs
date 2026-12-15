using GrannyView.Core.Photos;
using GrannyView.Core.Sync;
using Windows.Storage.Streams;

namespace GrannyView.Core.Sources;

/// <summary>A connected SD card or camera that photos can be read from. Never writes to the device.</summary>
public interface IImportSource
{
    string DisplayName { get; }

    /// <summary>Lists every photo on the device. <paramref name="found"/> gets the running count while scanning.</summary>
    Task<IReadOnlyList<PhotoItem>> FindPhotosAsync(CancellationToken ct, IProgress<int>? found = null);

    /// <summary>A small (~200 px) thumbnail, or null if the device has none.</summary>
    Task<IRandomAccessStream?> GetThumbnailAsync(PhotoItem photo, CancellationToken ct);

    /// <summary>
    /// Copies <paramref name="photos"/> into <paramref name="destinationFolder"/>, reporting one
    /// <see cref="ImportedFile"/> per photo. Never overwrites an existing file.
    /// Throws <see cref="SourceDisconnectedException"/> when the device goes away.
    /// </summary>
    Task ImportAsync(IReadOnlyList<PhotoItem> photos, string destinationFolder, IProgress<ImportedFile> onEach, CancellationToken ct);
}
