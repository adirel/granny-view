using System.ComponentModel;
using GrannyView.Core.Photos;

namespace GrannyView.Core.Tests.Photos;

/// <summary>Selecting a whole shooting day from its header.</summary>
public class PhotoDayGroupTests
{
    private static PhotoItem P(string name, int day, int hour = 12) => new(name, name, 1, new DateTime(2026, 7, day, hour, 0, 0), "SD");

    private static (PhotoCatalog Catalog, PhotoDayGroup July3, PhotoDayGroup July1) TwoDays()
    {
        var catalog = new PhotoCatalog([P("a.jpg", 1, 9), P("b.jpg", 1, 18), P("c.jpg", 3), P("d.jpg", 3, 15), P("e.jpg", 3, 20)]);
        return (catalog, catalog.Groups[0], catalog.Groups[1]);
    }

    [Fact]
    public void SelectDay_SelectsEveryPhotoOfThatDayOnly()
    {
        var (catalog, july3, july1) = TwoDays();
        catalog.UnselectAll();
        july1.SetAllSelected(true);
        Assert.All(july1.Photos, p => Assert.True(p.IsSelected));
        Assert.All(july3.Photos, p => Assert.False(p.IsSelected));
        Assert.Equal(2, catalog.SelectedCount);
    }

    [Fact]
    public void UnselectDay_UnselectsEveryPhotoOfThatDayOnly()
    {
        var (catalog, july3, july1) = TwoDays();
        july3.SetAllSelected(false);
        Assert.All(july3.Photos, p => Assert.False(p.IsSelected));
        Assert.All(july1.Photos, p => Assert.True(p.IsSelected));
        Assert.Equal(2, catalog.SelectedCount);
    }

    [Fact]
    public void DayState_AllNoneOrSome()
    {
        var (_, july3, _) = TwoDays();
        Assert.True(july3.IsAllSelected);
        july3.Photos[0].IsSelected = false;
        Assert.Null(july3.IsAllSelected);
        july3.SetAllSelected(false);
        Assert.False(july3.IsAllSelected);
    }

    [Fact]
    public void CheckingTheDayBox_SelectsTheDay_UncheckingUnselects()
    {
        var (catalog, july3, _) = TwoDays();
        catalog.UnselectAll();
        july3.IsAllSelected = true;
        Assert.All(july3.Photos, p => Assert.True(p.IsSelected));
        july3.IsAllSelected = false;
        Assert.All(july3.Photos, p => Assert.False(p.IsSelected));
    }

    /// <summary>
    /// The checkbox is bound both ways: every change it is told about is written straight back, the way
    /// the real checkbox does. Ticking must still select the whole day.
    /// </summary>
    private static void BindLikeACheckBox(PhotoDayGroup day)
    {
        ((INotifyPropertyChanged)day).PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(PhotoDayGroup.IsAllSelected)) day.IsAllSelected = day.IsAllSelected;
        };
    }

    [Fact]
    public void TickingABoundDayBox_SelectsTheWholeDay()
    {
        var (catalog, july3, _) = TwoDays();
        catalog.UnselectAll();
        BindLikeACheckBox(july3);
        july3.IsAllSelected = true;
        Assert.All(july3.Photos, p => Assert.True(p.IsSelected));
        Assert.True(july3.IsAllSelected);
    }

    [Fact]
    public void TickingABoundDayBox_WhenPartlySelected_SelectsTheWholeDay()
    {
        var (_, july3, _) = TwoDays();
        july3.Photos[0].IsSelected = false;
        BindLikeACheckBox(july3);
        july3.IsAllSelected = true;
        Assert.All(july3.Photos, p => Assert.True(p.IsSelected));
    }

    [Fact]
    public void UntickingABoundDayBox_UnselectsTheWholeDay()
    {
        var (_, july3, _) = TwoDays();
        BindLikeACheckBox(july3);
        july3.IsAllSelected = false;
        Assert.All(july3.Photos, p => Assert.False(p.IsSelected));
        Assert.False(july3.IsAllSelected);
    }

    [Fact]
    public void DayCounts_FollowTheTiles()
    {
        var (_, july3, _) = TwoDays();
        Assert.Equal(3, july3.SelectedCount);
        july3.Photos[1].IsSelected = false;
        Assert.Equal(2, july3.SelectedCount);
        Assert.Equal(3, july3.Count);
    }

    [Fact]
    public void TogglingAPhoto_NotifiesTheDayHeader()
    {
        var (_, july3, _) = TwoDays();
        var changed = new List<string?>();
        ((INotifyPropertyChanged)july3).PropertyChanged += (_, e) => changed.Add(e.PropertyName);
        july3.Photos[0].IsSelected = false;
        Assert.Contains(nameof(PhotoDayGroup.IsAllSelected), changed);
        Assert.Contains(nameof(PhotoDayGroup.SelectedCount), changed);
    }
}
