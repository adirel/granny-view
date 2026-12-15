using GrannyView.Core.Sources;

namespace GrannyView.Core.Tests.Sources;

public class PresenceTrackerTests
{
    [Fact]
    public void FirstSight_IsNew()
    {
        var t = new PresenceTracker();
        Assert.Equal(["E:\\"], t.Update(["E:\\"]));
    }

    [Fact]
    public void StillPresent_IsNotNewAgain()
    {
        var t = new PresenceTracker();
        t.Update(["E:\\"]);
        Assert.Empty(t.Update(["E:\\"]));
    }

    [Fact]
    public void ReinsertedAfterRemoval_IsNewAgain()
    {
        var t = new PresenceTracker();
        t.Update(["E:\\"]);
        t.Update([]);
        Assert.Equal(["E:\\"], t.Update(["E:\\"]));
    }

    [Fact]
    public void Primed_IsNotNew_UntilRemovedAndReinserted()
    {
        var t = new PresenceTracker();
        t.Prime(["E:\\"]);
        Assert.Empty(t.Update(["E:\\"]));
        t.Update([]);
        Assert.Equal(["E:\\"], t.Update(["E:\\"]));
    }

    [Fact]
    public void Forget_MakesEverythingPresentNewAgain()
    {
        var t = new PresenceTracker();
        t.Update(["E:\\", "F:\\"]);
        t.Forget();
        Assert.Equal(["E:\\", "F:\\"], t.Update(["E:\\", "F:\\"]));
    }

    [Fact]
    public void IgnoresCase()
    {
        var t = new PresenceTracker();
        t.Update(["e:\\"]);
        Assert.Empty(t.Update(["E:\\"]));
    }
}
