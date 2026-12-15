using GrannyView.Core.Naming;

namespace GrannyView.Core.Tests.Naming;

/// <summary>The camera import lands in a temporary folder (with sub-folders); photos must end up flat in the day folder.</summary>
public sealed class StagingFolderTests : IDisposable
{
    private readonly string _day = Path.Combine(Path.GetTempPath(), "gv-day-" + Guid.NewGuid().ToString("N"));
    private string Staging => Path.Combine(_day, ".granny-import-1234abcd");

    public StagingFolderTests() => Directory.CreateDirectory(_day);

    private string Put(string relativeToStaging, byte b = 1)
    {
        var path = Path.Combine(Staging, relativeToStaging);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, [b]);
        return path;
    }

    [Fact]
    public void Find_FileInNestedSubfolder_IsFound()
    {
        var nested = Put(Path.Combine("2026-12-12", "100NIKON", "DSC_2558.JPG"));
        Assert.Equal(nested, StagingFolder.Find(Staging, "DSC_2558.JPG"));
    }

    [Fact]
    public void Find_MissingFile_IsNull() =>
        Assert.Null(StagingFolder.Find(Staging, "nope.jpg"));

    [Fact]
    public void Flatten_MovesEveryFileIntoTheDayFolder_AndRemovesTheStagingFolder()
    {
        Put(Path.Combine("2026-12-12", "a.jpg"));
        Put(Path.Combine("x", "y", "b.jpg"));
        var moved = StagingFolder.FlattenInto(Staging, _day);
        Assert.Equal(2, moved.Count);
        Assert.True(File.Exists(Path.Combine(_day, "a.jpg")));
        Assert.True(File.Exists(Path.Combine(_day, "b.jpg")));
        Assert.False(Directory.Exists(Staging));
        Assert.Empty(Directory.GetDirectories(_day));
    }

    [Fact]
    public void Flatten_NeverOverwrites()
    {
        File.WriteAllBytes(Path.Combine(_day, "a.jpg"), [9]);
        Put(Path.Combine("sub", "a.jpg"), 1);
        StagingFolder.FlattenInto(Staging, _day);
        Assert.Equal([9], File.ReadAllBytes(Path.Combine(_day, "a.jpg")));
        Assert.Equal([1], File.ReadAllBytes(Path.Combine(_day, "a (2).jpg")));
    }

    public void Dispose()
    {
        try { Directory.Delete(_day, recursive: true); } catch (IOException) { }
    }
}
