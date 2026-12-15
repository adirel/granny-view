using GrannyView.Core.Naming;
using GrannyView.Core.Photos;
using GrannyView.Core.Sync;
using Windows.Storage;
using Windows.Storage.FileProperties;
using Windows.Storage.Streams;

namespace GrannyView.Core.Sources;

/// <summary>
/// Reads photos straight from a card's DCIM folder (fallback when the import service has nothing, design §6.2).
/// Only reads the card; copies never overwrite.
/// </summary>
public sealed class FolderScanSource : IImportSource
{
    private readonly string _root;

    public FolderScanSource(string rootPath, string displayName)
    {
        _root = rootPath;
        DisplayName = displayName;
    }

    public string DisplayName { get; }

    public Task<IReadOnlyList<PhotoItem>> FindPhotosAsync(CancellationToken ct, IProgress<int>? found = null) => Task.Run<IReadOnlyList<PhotoItem>>(() =>
    {
        var dcim = Path.Combine(_root, "DCIM");
        var scanRoot = Directory.Exists(dcim) ? dcim : _root;
        var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true };
        var photos = new List<PhotoItem>();
        foreach (var path in Directory.EnumerateFiles(scanRoot, "*", options))
        {
            ct.ThrowIfCancellationRequested();
            if (!PhotoFormats.IsPhoto(path)) continue;
            var info = new FileInfo(path);
            var taken = ExifDateReader.TryRead(path) ?? info.LastWriteTime;
            photos.Add(new PhotoItem(path, info.Name, info.Length, taken, DisplayName));
            if (photos.Count % 25 == 0) found?.Report(photos.Count);
        }
        found?.Report(photos.Count);
        return photos;
    }, ct);

    public async Task<IRandomAccessStream?> GetThumbnailAsync(PhotoItem photo, CancellationToken ct)
    {
        try
        {
            // Fast path: the small preview the camera stored in the first kilobytes of the JPEG. Rotated
            // (portrait) photos use Windows's thumbnail instead, which is turned the right way up.
            var preview = await Task.Run(() => ReadPreview(photo.Id), ct);
            if (preview is not null) return preview;

            var file = await StorageFile.GetFileFromPathAsync(photo.Id).AsTask(ct);
            return await file.GetThumbnailAsync(ThumbnailMode.SingleItem, 200).AsTask(ct);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Runtime.InteropServices.COMException)
        {
            return null;
        }
    }

    private static IRandomAccessStream? ReadPreview(string path)
    {
        if (!PhotoFormats.IsJpeg(path)) return null;
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 64 * 1024);
        var found = ExifThumbnail.TryRead(file);
        if (found is null || found.Orientation != 1) return null;
        return new MemoryStream(found.Jpeg).AsRandomAccessStream();
    }

    public Task ImportAsync(IReadOnlyList<PhotoItem> photos, string destinationFolder, IProgress<ImportedFile> onEach, CancellationToken ct) =>
        Task.Run(() =>
        {
            foreach (var photo in photos)
            {
                ct.ThrowIfCancellationRequested();
                onEach.Report(CopyOne(photo, destinationFolder));
            }
        }, ct);

    private ImportedFile CopyOne(PhotoItem photo, string destinationFolder)
    {
        try
        {
            var target = DestinationPlanner.UniquePath(destinationFolder, photo.FileName, File.Exists);
            File.Copy(photo.Id, target, overwrite: false);
            return new ImportedFile(photo, target, null);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            if (!Directory.Exists(_root)) throw new SourceDisconnectedException(DisplayName, ex);
            return new ImportedFile(photo, null, ex.Message);
        }
    }
}
