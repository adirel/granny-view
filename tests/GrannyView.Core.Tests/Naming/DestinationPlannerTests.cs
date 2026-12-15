using GrannyView.Core.Naming;

namespace GrannyView.Core.Tests.Naming;

public class DestinationPlannerTests
{
    [Fact]
    public void DayFolder_UsesIsoDate() =>
        Assert.Equal(Path.Combine(@"C:\Pics", "2026-12-15"),
            DestinationPlanner.DayFolder(@"C:\Pics", new DateTime(2026, 12, 15, 23, 59, 0)));

    [Fact]
    public void UniquePath_NoClash_ReturnsName() =>
        Assert.Equal(Path.Combine(@"C:\D", "IMG_0001.JPG"),
            DestinationPlanner.UniquePath(@"C:\D", "IMG_0001.JPG", _ => false));

    [Fact]
    public void UniquePath_ExistingFiles_AddsNextSuffix()
    {
        var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { Path.Combine(@"C:\D", "IMG_0001.JPG"), Path.Combine(@"C:\D", "IMG_0001 (2).JPG") };
        Assert.Equal(Path.Combine(@"C:\D", "IMG_0001 (3).JPG"),
            DestinationPlanner.UniquePath(@"C:\D", "IMG_0001.JPG", taken.Contains));
    }
}
