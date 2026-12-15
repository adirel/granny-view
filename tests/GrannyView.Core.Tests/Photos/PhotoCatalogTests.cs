using GrannyView.Core.Editing;
using GrannyView.Core.Photos;

namespace GrannyView.Core.Tests.Photos;

public class PhotoCatalogTests
{
    private static PhotoItem P(string name, DateTime taken) => new(name, name, 1, taken, "SD");

    [Fact]
    public void Groups_NewestDayFirst_NewestPhotoFirst()
    {
        var morning = P("m.jpg", new DateTime(2026, 7, 1, 9, 0, 0));
        var evening = P("e.jpg", new DateTime(2026, 7, 1, 18, 0, 0));
        var later = P("l.jpg", new DateTime(2026, 7, 3, 12, 0, 0));
        var catalog = new PhotoCatalog([morning, later, evening]);

        Assert.Equal([new DateOnly(2026, 7, 3), new DateOnly(2026, 7, 1)], catalog.Groups.Select(g => g.Day));
        Assert.Equal([evening, morning], catalog.Groups[1].Photos);
    }

    [Fact]
    public void AllSelectedByDefault_CountEqualsTotal()
    {
        var catalog = new PhotoCatalog([P("a", DateTime.Now), P("b", DateTime.Now)]);
        Assert.Equal(2, catalog.SelectedCount);
        Assert.Equal(2, catalog.Selected.Count);
    }

    [Fact]
    public void UnselectAll_CountZero()
    {
        var catalog = new PhotoCatalog([P("a", DateTime.Now), P("b", DateTime.Now)]);
        catalog.UnselectAll();
        Assert.Equal(0, catalog.SelectedCount);
        catalog.SelectAll();
        Assert.Equal(2, catalog.SelectedCount);
    }

    [Fact]
    public void TogglingUpdatesCount()
    {
        var a = P("a", DateTime.Now);
        var catalog = new PhotoCatalog([a, P("b", DateTime.Now)]);
        catalog.SetSelected(a, false);
        Assert.Equal(1, catalog.SelectedCount);
        a.IsSelected = true; // direct change on the item (e.g. tile click) is tracked too
        Assert.Equal(2, catalog.SelectedCount);
    }

    [Fact]
    public void EditingSelects()
    {
        var a = P("a", DateTime.Now);
        var catalog = new PhotoCatalog([a]);
        catalog.SetSelected(a, false);
        a.Edit = new EditRecipe(Contrast: 0.2);
        Assert.True(a.IsSelected);
        Assert.Equal(1, catalog.SelectedCount);
    }
}
