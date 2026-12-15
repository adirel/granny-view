using GrannyView.Core.Editing;
using GrannyView.Core.History;
using GrannyView.Core.Sync;
using GrannyView.Core.Tests.Fakes;

namespace GrannyView.Core.Tests.Sync;

public sealed class SyncServiceTests : IDisposable
{
    private static readonly DateTime Today = new(2026, 12, 15, 10, 0, 0);
    private readonly string _tmp = Path.Combine(Path.GetTempPath(), "gv-sync-" + Guid.NewGuid().ToString("N"));
    private readonly ImportHistory _history;
    private readonly FakeImportSource _card = new();
    private readonly FakeEditRenderer _renderer = new();
    private readonly SyncService _sync;

    public SyncServiceTests()
    {
        Directory.CreateDirectory(_tmp);
        _history = new ImportHistory(Path.Combine(_tmp, "imports.db"));
        _sync = new SyncService(_history, _renderer, () => Today);
    }

    private string Root => Path.Combine(_tmp, "Pictures");
    private string DayFolder => Path.Combine(Root, "2026-12-15");

    private sealed class Collect : IProgress<SyncProgress>
    {
        public List<SyncProgress> Items { get; } = new();
        public Action<SyncProgress>? OnReport { get; init; }
        public void Report(SyncProgress value) { Items.Add(value); OnReport?.Invoke(value); }
    }

    private Task<SyncResult> Run(CancellationToken ct = default, Collect? progress = null) =>
        _sync.SyncAsync(_card, _card.Photos, Root, progress ?? new Collect(), ct);

    [Fact]
    public void OnlyNew_FiltersRecorded()
    {
        var a = _card.Add("a.jpg");
        var b = _card.Add("b.jpg");
        _history.Record(a.Key, "x");
        Assert.Equal([b], _sync.OnlyNew(_card.Photos));
    }

    [Fact]
    public async Task Sync_CopiesSelectedToDayFolderAndRecords()
    {
        var a = _card.Add("a.jpg");
        var result = await Run();
        Assert.Equal(SyncOutcome.Completed, result.Outcome);
        Assert.Equal(1, result.Saved);
        Assert.Equal(DayFolder, result.DestinationFolder);
        Assert.True(File.Exists(Path.Combine(DayFolder, "a.jpg")));
        Assert.True(_history.Contains(a.Key));
    }

    [Fact]
    public async Task Sync_UnselectedNotRecorded_ShowAgain()
    {
        var a = _card.Add("a.jpg");
        var b = _card.Add("b.jpg");
        await _sync.SyncAsync(_card, [a], Root, new Collect(), default);
        Assert.Equal([b], _sync.OnlyNew(_card.Photos));
    }

    [Fact]
    public async Task Sync_SameNameTwice_BothSaved()
    {
        _card.Add("IMG_0001.JPG", [1], folder: "100CANON");
        _card.Add("IMG_0001.JPG", [2, 2], folder: "101CANON");
        var result = await Run();
        Assert.Equal(2, result.Saved);
        Assert.True(File.Exists(Path.Combine(DayFolder, "IMG_0001.JPG")));
        Assert.True(File.Exists(Path.Combine(DayFolder, "IMG_0001 (2).JPG")));
    }

    [Fact]
    public async Task Sync_SameDayTwice_ReusesFolderNoOverwrite()
    {
        _card.Add("a.jpg", [1]);
        await Run();
        var second = new FakeImportSource();
        second.Add("a.jpg", [7, 7]);
        await _sync.SyncAsync(second, second.Photos, Root, new Collect(), default);

        Assert.Single(Directory.GetDirectories(Root));
        Assert.Equal([1], File.ReadAllBytes(Path.Combine(DayFolder, "a.jpg")));
        Assert.Equal([7, 7], File.ReadAllBytes(Path.Combine(DayFolder, "a (2).jpg")));
    }

    [Fact]
    public async Task Sync_SourceDisconnects_KeepsDoneAndReports()
    {
        for (var i = 0; i < 5; i++) _card.Add($"p{i}.jpg");
        _card.DisconnectAfter = 2;
        var result = await Run();
        Assert.Equal(SyncOutcome.SourceLost, result.Outcome);
        Assert.Equal(2, result.Saved);
        Assert.Equal(2, _history.Count);
    }

    [Fact]
    public async Task Sync_Cancelled_KeepsDone()
    {
        for (var i = 0; i < 5; i++) _card.Add($"p{i}.jpg");
        using var cts = new CancellationTokenSource();
        var progress = new Collect { OnReport = p => { if (p.Done == 2) cts.Cancel(); } };
        var result = await Run(cts.Token, progress);
        Assert.Equal(SyncOutcome.Cancelled, result.Outcome);
        Assert.Equal(2, result.Saved);
        Assert.Equal(2, _history.Count);
    }

    [Fact]
    public async Task Sync_PerFileError_SkippedAndContinues()
    {
        _card.Add("a.jpg");
        var bad = _card.Add("b.jpg");
        _card.Add("c.jpg");
        _card.FailIds.Add(bad.Id);
        var result = await Run();
        Assert.Equal(SyncOutcome.Completed, result.Outcome);
        Assert.Equal(2, result.Saved);
        Assert.Equal(bad, Assert.Single(result.Skipped).Photo);
        Assert.False(_history.Contains(bad.Key));
    }

    [Fact]
    public async Task Sync_DestinationRootUnavailable_FailsBeforeCopy()
    {
        _card.Add("a.jpg");
        var root = Path.Combine(_tmp, "no-such-drive", "Pictures");
        var result = await _sync.SyncAsync(_card, _card.Photos, root, new Collect(), default);
        Assert.Equal(SyncOutcome.DestinationUnavailable, result.Outcome);
        Assert.Equal(0, _card.ImportCalls);
        Assert.False(Directory.Exists(root));
    }

    [Fact]
    public async Task Sync_EditReplace_WritesEditedOverCopy()
    {
        var a = _card.Add("IMG_1.jpg");
        a.Edit = new EditRecipe(Warmth: 0.5);
        a.EditMode = EditSaveMode.Replace;
        await Run();
        Assert.Equal(["IMG_1.jpg"], Directory.GetFiles(DayFolder).Select(Path.GetFileName));
        Assert.Equal("EDITED", File.ReadAllText(Path.Combine(DayFolder, "IMG_1.jpg")));
    }

    [Fact]
    public async Task Sync_EditCopy_KeepsOriginalAddsEdited()
    {
        var a = _card.Add("IMG_1.jpg", [5]);
        a.Edit = new EditRecipe(Warmth: 0.5);
        a.EditMode = EditSaveMode.Copy;
        await Run();
        Assert.Equal([5], File.ReadAllBytes(Path.Combine(DayFolder, "IMG_1.jpg")));
        Assert.Equal("EDITED", File.ReadAllText(Path.Combine(DayFolder, "IMG_1_edited.jpg")));
    }

    [Fact]
    public async Task Sync_EditRenderFails_KeepsOriginalAndReports()
    {
        var a = _card.Add("IMG_1.jpg", [5]);
        a.Edit = new EditRecipe(Warmth: 0.5);
        _renderer.Fail = true;
        var result = await Run();
        Assert.Equal(1, result.Saved);
        Assert.Equal([5], File.ReadAllBytes(Path.Combine(DayFolder, "IMG_1.jpg")));
        Assert.Equal(a, Assert.Single(result.Skipped).Photo);
    }

    [Fact]
    public async Task Sync_ReportsProgressDoneEqualsTotal()
    {
        _card.Add("a.jpg", [1, 1]);
        _card.Add("b.jpg", [1, 1, 1]);
        var progress = new Collect();
        await Run(progress: progress);
        var last = progress.Items[^1];
        Assert.Equal(2, last.Done);
        Assert.Equal(2, last.Total);
        Assert.Equal(5, last.BytesDone);
        Assert.Equal(5, last.BytesTotal);
    }

    [Fact]
    public async Task Sync_AlreadyRecordedPhotos_NotCopiedAgain()
    {
        var a = _card.Add("a.jpg");
        _card.Add("b.jpg");
        _history.Record(a.Key, "earlier");
        var result = await Run();
        Assert.Equal(1, result.Saved);
        Assert.False(File.Exists(Path.Combine(DayFolder, "a.jpg")));
    }

    [Fact]
    public async Task Sync_UnexpectedSourceError_ReportsFailedWithSavedCount()
    {
        for (var i = 0; i < 3; i++) _card.Add($"p{i}.jpg");
        _card.ThrowAfter = (2, new InvalidOperationException("device said no"));
        var result = await Run();
        Assert.Equal(SyncOutcome.Failed, result.Outcome);
        Assert.Equal(2, result.Saved);
        Assert.Equal(2, _history.Count);
    }

    public void Dispose()
    {
        _history.Dispose();
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_tmp, true); } catch (IOException) { }
    }
}
