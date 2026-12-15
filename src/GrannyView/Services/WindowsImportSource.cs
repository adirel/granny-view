using System.Runtime.InteropServices;
using GrannyView.Core.Naming;
using GrannyView.Core.Photos;
using GrannyView.Core.Sources;
using GrannyView.Core.Sync;
using Windows.Media.Import;
using Windows.Storage;
using Windows.Storage.Streams;

namespace GrannyView.Services;

/// <summary>An SD card, camera or phone read through the Windows photo-import service (design §6.2).</summary>
public sealed class WindowsImportSource : IImportSource
{
    // Device-gone HRESULTs: ERROR_DEVICE_NOT_CONNECTED, ERROR_NOT_READY, ERROR_GEN_FAILURE.
    private static readonly int[] DeviceGone = [unchecked((int)0x8007048F), unchecked((int)0x80070015), unchecked((int)0x8007001F)];

    private readonly PhotoImportSource _source;
    private readonly Dictionary<string, PhotoImportItem> _items = new();
    private PhotoImportSession? _session;
    private PhotoImportFindItemsResult? _found;

    public WindowsImportSource(PhotoImportSource source) => _source = source;

    public string Id => _source.Id;

    public string DisplayName => string.IsNullOrWhiteSpace(_source.DisplayName) ? _source.Model : _source.DisplayName;

    public async Task<IReadOnlyList<PhotoItem>> FindPhotosAsync(CancellationToken ct, IProgress<int>? found = null)
    {
        try
        {
            _session?.Dispose();
            _items.Clear();
            _session = _source.CreateImportSession();
            _found = await _session.FindItemsAsync(PhotoImportContentTypeFilter.OnlyImages, PhotoImportItemSelectionMode.SelectAll)
                .AsTask(ct, new CountProgress(found));

            var photos = new List<PhotoItem>();
            foreach (var item in _found.FoundItems)
            {
                if (!PhotoFormats.IsPhoto(item.Name)) continue;
                var id = item.ItemKey.ToString();
                _items[id] = item;
                photos.Add(new PhotoItem(id, item.Name, (long)item.SizeInBytes, item.Date.LocalDateTime, DisplayName));
            }
            return photos;
        }
        catch (COMException ex) when (DeviceGone.Contains(ex.HResult))
        {
            throw new SourceDisconnectedException(DisplayName, ex);
        }
    }

    public async Task<IRandomAccessStream?> GetThumbnailAsync(PhotoItem photo, CancellationToken ct)
    {
        if (!_items.TryGetValue(photo.Id, out var item)) return null;
        if (item.Thumbnail is null)
        {
            DetectionLog.Note($"{DisplayName}: no thumbnail from the device for {photo.FileName}");
            return null;
        }
        // Copy into memory: the device stream may be closed or slow by the time the image decodes it.
        using var device = await item.Thumbnail.OpenReadAsync().AsTask(ct);
        var memory = new InMemoryRandomAccessStream();
        await RandomAccessStream.CopyAsync(device, memory).AsTask(ct);
        memory.Seek(0);
        return memory;
    }

    private sealed class CountProgress(IProgress<int>? target) : IProgress<uint>
    {
        public void Report(uint value) => target?.Report((int)value);
    }

    public async Task ImportAsync(IReadOnlyList<PhotoItem> photos, string destinationFolder, IProgress<ImportedFile> onEach, CancellationToken ct)
    {
        // A find result is used for one import only: the edit preview and the real sync each scan afresh,
        // so an earlier import can never leave the result unusable.
        PhotoImportSession session;
        PhotoImportFindItemsResult found;
        var items = new Dictionary<string, PhotoImportItem>();
        try
        {
            session = _source.CreateImportSession();
            found = await session.FindItemsAsync(PhotoImportContentTypeFilter.OnlyImages, PhotoImportItemSelectionMode.SelectNone).AsTask(ct);
            foreach (var item in found.FoundItems) items[item.ItemKey.ToString()] = item;
        }
        catch (COMException ex) when (DeviceGone.Contains(ex.HResult))
        {
            throw new SourceDisconnectedException(DisplayName, ex);
        }

        // Windows names imported files itself; import into a private staging folder inside the day
        // folder and then move each file next to it under a name that never overwrites (spec §6.6).
        var staging = Path.Combine(destinationFolder, ".granny-import-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(staging);
        var reported = new HashSet<string>();
        var byKey = photos.ToDictionary(p => p.Id);

        try
        {
            foreach (var p in photos)
                if (items.TryGetValue(p.Id, out var item)) item.IsSelected = true;

            session.DestinationFolder = await StorageFolder.GetFolderFromPathAsync(staging).AsTask(ct);
            session.SubfolderCreationMode = PhotoImportSubfolderCreationMode.DoNotCreateSubfolders;

            void OnImported(PhotoImportFindItemsResult _, PhotoImportItemImportedEventArgs e)
            {
                var id = e.ImportedItem.ItemKey.ToString();
                if (!byKey.TryGetValue(id, out var photo)) return;
                reported.Add(id);
                try { onEach.Report(MoveOut(photo, staging, destinationFolder, e.ImportedItem.ImportedFileNames)); }
                catch (Exception ex) { onEach.Report(new ImportedFile(photo, null, ex.Message)); }
            }

            found.ItemImported += OnImported;
            try
            {
                await found.ImportItemsAsync().AsTask(ct);
            }
            catch (COMException ex) when (DeviceGone.Contains(ex.HResult))
            {
                throw new SourceDisconnectedException(DisplayName, ex);
            }
            finally
            {
                found.ItemImported -= OnImported;
                session.Dispose();
            }

            foreach (var p in photos)
                if (!reported.Contains(p.Id)) onEach.Report(new ImportedFile(p, null, "not imported"));
        }
        finally
        {
            // Never leave a temporary folder (or sub-folders) in the day folder: anything the service put
            // there that was not moved yet goes flat into the day folder, never overwriting.
            try
            {
                var leftovers = StagingFolder.FlattenInto(staging, destinationFolder);
                if (leftovers.Count > 0) DetectionLog.Note($"{DisplayName}: moved {leftovers.Count} leftover file(s) out of the import folder");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                CrashLog.Write(ex);
            }
        }
    }

    private static ImportedFile MoveOut(PhotoItem photo, string staging, string destinationFolder, IReadOnlyList<string> importedNames)
    {
        var ext = Path.GetExtension(photo.FileName);
        var name = importedNames.FirstOrDefault(n => Path.GetExtension(n).Equals(ext, StringComparison.OrdinalIgnoreCase))
                   ?? importedNames.FirstOrDefault(n => PhotoFormats.IsPhoto(n))
                   ?? importedNames.FirstOrDefault();
        name = Path.GetFileName(name);
        if (name is null) return new ImportedFile(photo, null, "not imported");
        // The import service may create sub-folders inside the staging folder: look anywhere below it.
        var from = StagingFolder.Find(staging, name);
        if (from is null) return new ImportedFile(photo, null, "not imported");
        var to = DestinationPlanner.UniquePath(destinationFolder, photo.FileName, File.Exists);
        try
        {
            File.Move(from, to, overwrite: false);
            return new ImportedFile(photo, to, null);
        }
        catch (IOException ex) { return new ImportedFile(photo, null, ex.Message); }
    }
}
