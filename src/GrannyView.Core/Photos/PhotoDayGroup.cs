using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace GrannyView.Core.Photos;

/// <summary>
/// Photos taken on one day, newest first. The day header can select or unselect the whole day, and shows
/// how many of the day's photos are selected.
/// </summary>
public sealed partial class PhotoDayGroup : ObservableObject
{
    public PhotoDayGroup(DateOnly day, IReadOnlyList<PhotoItem> photos)
    {
        Day = day;
        Photos = photos;
        foreach (var p in photos) p.PropertyChanged += OnPhotoChanged;
        Recount();
    }

    public DateOnly Day { get; }

    public IReadOnlyList<PhotoItem> Photos { get; }

    public int Count => Photos.Count;

    [ObservableProperty]
    public partial int SelectedCount { get; private set; }

    /// <summary>
    /// True when every photo of the day is selected, false when none is, null when some are.
    /// Setting it (the day's checkbox) selects or unselects the whole day.
    /// </summary>
    public bool? IsAllSelected
    {
        get => SelectedCount == Count ? true : SelectedCount == 0 ? false : null;
        set => SetAllSelected(value == true);
    }

    public void SetAllSelected(bool selected)
    {
        foreach (var p in Photos) p.IsSelected = selected;
    }

    partial void OnSelectedCountChanged(int value) => OnPropertyChanged(nameof(IsAllSelected));

    private void OnPhotoChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PhotoItem.IsSelected)) Recount();
    }

    private void Recount() => SelectedCount = Photos.Count(p => p.IsSelected);
}
