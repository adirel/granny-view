using GrannyView.Core.Naming;
using GrannyView.Core.Photos;
using GrannyView.Core.Sources;
using GrannyView.Core.Sync;
using Windows.Storage.Streams;

namespace GrannyView.Core.Tests.Fakes;

/// <summary>An in-memory card: photo id → bytes. Can fail per file or disconnect after N files.</summary>
public sealed class FakeImportSource : IImportSource
{
    private readonly Dictionary<string, byte[]> _contents = new();

    public string DisplayName => "Fake card";
    public List<PhotoItem> Photos { get; } = new();
    public HashSet<string> FailIds { get; } = new();
    public int? DisconnectAfter { get; set; }
    public (int After, Exception Error)? ThrowAfter { get; set; }
    public int ImportCalls { get; private set; }

    public PhotoItem Add(string fileName, byte[]? bytes = null, DateTime? taken = null, string? folder = null)
    {
        var id = $"{folder ?? "100"}/{fileName}";
        var data = bytes ?? [1, 2, 3];
        var photo = new PhotoItem(id, fileName, data.Length, taken ?? new DateTime(2026, 7, 1, 9, 0, 0), DisplayName);
        _contents[id] = data;
        Photos.Add(photo);
        return photo;
    }

    public Task<IReadOnlyList<PhotoItem>> FindPhotosAsync(CancellationToken ct, IProgress<int>? found = null) => Task.FromResult<IReadOnlyList<PhotoItem>>(Photos);

    public Task<IRandomAccessStream?> GetThumbnailAsync(PhotoItem photo, CancellationToken ct) => Task.FromResult<IRandomAccessStream?>(null);

    public Task ImportAsync(IReadOnlyList<PhotoItem> photos, string destinationFolder, IProgress<ImportedFile> onEach, CancellationToken ct)
    {
        ImportCalls++;
        var done = 0;
        foreach (var p in photos)
        {
            ct.ThrowIfCancellationRequested();
            if (DisconnectAfter == done) throw new SourceDisconnectedException(DisplayName);
            if (ThrowAfter is { } t && t.After == done) throw t.Error;
            if (FailIds.Contains(p.Id))
            {
                onEach.Report(new ImportedFile(p, null, "read error"));
            }
            else
            {
                var target = DestinationPlanner.UniquePath(destinationFolder, p.FileName, File.Exists);
                File.WriteAllBytes(target, _contents[p.Id]);
                onEach.Report(new ImportedFile(p, target, null));
            }
            done++;
        }
        return Task.CompletedTask;
    }
}
