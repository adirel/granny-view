using GrannyView.Core.Sources;
using GrannyView.Core.Sync;

namespace GrannyView.Core.Tests.Sources;

public sealed class FolderScanSourceTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "gv-card-" + Guid.NewGuid().ToString("N"));
    private readonly string _dest = Path.Combine(Path.GetTempPath(), "gv-dest-" + Guid.NewGuid().ToString("N"));

    public FolderScanSourceTests() => Directory.CreateDirectory(_dest);

    private string Put(string relative, byte[]? bytes = null)
    {
        var path = Path.Combine(_root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, bytes ?? [1, 2, 3]);
        return path;
    }

    private sealed class Collect : IProgress<ImportedFile>
    {
        public List<ImportedFile> Items { get; } = new();
        public void Report(ImportedFile value) => Items.Add(value);
    }

    private sealed class Counts : IProgress<int>
    {
        public List<int> Values { get; } = new();
        public void Report(int value) { lock (Values) Values.Add(value); }
    }

    [Fact]
    public async Task Scan_ReportsHowManyPhotosFoundSoFar()
    {
        for (var i = 0; i < 60; i++) Put($@"DCIM\100\p{i:D3}.jpg");
        Put(@"DCIM\100\clip.mp4");
        var counts = new Counts();
        var found = await new FolderScanSource(_root, "SD").FindPhotosAsync(default, counts);
        Assert.NotEmpty(counts.Values);
        Assert.Equal(counts.Values.Order(), counts.Values);   // only goes up
        Assert.Equal(found.Count, counts.Values[^1]);          // ends at the total
    }

    [Fact]
    public async Task Thumbnail_ForJpegOnCard_IsReturned()
    {
        Put(@"DCIM\100\x.jpg", File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "exif_2024-07-01.jpg")));
        var source = new FolderScanSource(_root, "SD");
        var photo = (await source.FindPhotosAsync(default)).Single();
        using var thumb = await source.GetThumbnailAsync(photo, default);
        Assert.NotNull(thumb);
        Assert.True(thumb!.Size > 0);
    }

    [Fact]
    public async Task Scan_FindsPhotosOnly()
    {
        Put(@"DCIM\100\a.jpg"); Put(@"DCIM\100\b.mp4"); Put(@"DCIM\101\c.CR2");
        var found = await new FolderScanSource(_root, "SD").FindPhotosAsync(default);
        Assert.Equal(["a.jpg", "c.CR2"], found.Select(p => p.FileName).Order());
        Assert.All(found, p => Assert.Equal("SD", p.SourceName));
    }

    [Fact]
    public async Task Scan_ReadsExifDate()
    {
        Put(@"DCIM\100\x.jpg", File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "exif_2024-07-01.jpg")));
        var found = await new FolderScanSource(_root, "SD").FindPhotosAsync(default);
        Assert.Equal(new DateTime(2024, 7, 1, 10, 0, 0), found.Single().DateTaken);
    }

    [Fact]
    public async Task Scan_NoExif_UsesLastWriteTime()
    {
        var path = Put(@"DCIM\100\broken.jpg", [0xFF, 0xD8, 0x00, 0x13]);
        File.SetLastWriteTime(path, new DateTime(2025, 1, 2, 8, 0, 0));
        var found = await new FolderScanSource(_root, "SD").FindPhotosAsync(default);
        Assert.Equal(new DateTime(2025, 1, 2, 8, 0, 0), found.Single().DateTaken);
    }

    [Fact]
    public async Task Import_CopiesWithoutTouchingSource()
    {
        var src = Put(@"DCIM\100\a.jpg", [9, 8, 7]);
        var before = File.GetLastWriteTimeUtc(src);
        var source = new FolderScanSource(_root, "SD");
        var found = await source.FindPhotosAsync(default);
        var progress = new Collect();

        await source.ImportAsync(found, _dest, progress, default);

        var result = Assert.Single(progress.Items);
        Assert.True(result.Succeeded);
        Assert.Equal([9, 8, 7], File.ReadAllBytes(result.DestinationPath!));
        Assert.Equal([9, 8, 7], File.ReadAllBytes(src));
        Assert.Equal(before, File.GetLastWriteTimeUtc(src));
    }

    [Fact]
    public async Task Import_ClashGetsSuffix()
    {
        Put(@"DCIM\100\a.jpg");
        File.WriteAllBytes(Path.Combine(_dest, "a.jpg"), [0]);
        var source = new FolderScanSource(_root, "SD");
        var progress = new Collect();

        await source.ImportAsync(await source.FindPhotosAsync(default), _dest, progress, default);

        Assert.Equal(Path.Combine(_dest, "a (2).jpg"), progress.Items.Single().DestinationPath);
        Assert.Equal([0], File.ReadAllBytes(Path.Combine(_dest, "a.jpg")));
    }

    [Fact]
    public async Task Import_RootGone_ThrowsSourceDisconnected()
    {
        Put(@"DCIM\100\a.jpg");
        var source = new FolderScanSource(_root, "SD");
        var found = await source.FindPhotosAsync(default);
        Directory.Delete(_root, true);

        await Assert.ThrowsAsync<SourceDisconnectedException>(() => source.ImportAsync(found, _dest, new Collect(), default));
    }

    public void Dispose()
    {
        foreach (var d in new[] { _root, _dest })
            try { Directory.Delete(d, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }
}
