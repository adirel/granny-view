using GrannyView.Core.History;

namespace GrannyView.Core.Tests.History;

public sealed class ImportHistoryTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "gv-hist-" + Guid.NewGuid().ToString("N"));
    private string DbPath => Path.Combine(_dir, "nested", "imports.db");
    private static readonly PhotoKey Key = new("IMG_1.JPG", 100, new DateTime(2026, 7, 1, 9, 0, 0));

    [Fact]
    public void Contains_Unknown_False()
    {
        using var h = new ImportHistory(DbPath);
        Assert.False(h.Contains(Key));
    }

    [Fact]
    public void Record_ThenContains_True()
    {
        using var h = new ImportHistory(DbPath);
        h.Record(Key, @"C:\Pics\2026-12-15\IMG_1.JPG");
        Assert.True(h.Contains(Key));
    }

    [Fact]
    public void Record_SameKeyTwice_NoThrow_CountOne()
    {
        using var h = new ImportHistory(DbPath);
        h.Record(Key, "a");
        h.Record(Key, "b");
        Assert.Equal(1, h.Count);
    }

    [Fact]
    public void Persists_AcrossInstances()
    {
        using (var h = new ImportHistory(DbPath)) h.Record(Key, "a");
        using var again = new ImportHistory(DbPath);
        Assert.True(again.Contains(Key));
    }

    [Fact]
    public void Clear_RemovesAll()
    {
        using var h = new ImportHistory(DbPath);
        h.Record(Key, "a");
        h.Clear();
        Assert.Equal(0, h.Count);
        Assert.False(h.Contains(Key));
    }

    [Fact]
    public void KeyIsCaseInsensitiveOnName()
    {
        using var h = new ImportHistory(DbPath);
        h.Record(Key, "a");
        Assert.True(h.Contains(Key with { FileName = "img_1.jpg" }));
    }

    [Fact]
    public void ConcurrentRecordAndContains_DoNotThrow()
    {
        using var h = new ImportHistory(DbPath);
        Parallel.For(0, 400, i =>
        {
            var key = new PhotoKey($"IMG_{i}.JPG", i, DateTime.Today);
            h.Record(key, "x");
            Assert.True(h.Contains(key));
        });
        Assert.Equal(400, h.Count);
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_dir, true); } catch (IOException) { }
    }
}
