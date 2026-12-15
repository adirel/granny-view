using GrannyView.Core.Sources;

namespace GrannyView.Core.Tests.Sources;

/// <summary>The 2-second drive poll: reports when the set of photo cards changes (insert or removal).</summary>
public class ChangeDetectorTests
{
    [Fact]
    public void FirstPoll_SetsBaseline_NoChange()
    {
        var d = new ChangeDetector();
        Assert.False(d.HasChanged(["D:\\"]));
    }

    [Fact]
    public void CardInserted_IsAChange()
    {
        var d = new ChangeDetector();
        d.HasChanged([]);
        Assert.True(d.HasChanged(["E:\\"]));
        Assert.False(d.HasChanged(["E:\\"]));
    }

    [Fact]
    public void CardRemovedThenReinserted_BothAreChanges()
    {
        var d = new ChangeDetector();
        d.HasChanged(["E:\\"]);
        Assert.True(d.HasChanged([]));
        Assert.True(d.HasChanged(["E:\\"]));
    }

    [Fact]
    public void SameSetInOtherOrder_IsNoChange()
    {
        var d = new ChangeDetector();
        d.HasChanged(["E:\\", "F:\\"]);
        Assert.False(d.HasChanged(["f:\\", "E:\\"]));
    }
}
