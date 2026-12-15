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
        set
        {
            // While the whole day is changing, the checkbox may echo the half-way state back: ignore it.
            if (_changingDay || value is null) return;
            SetAllSelected(value.Value);
        }
    }

    private bool _changingDay;

    public void SetAllSelected(bool selected)
    {
        // Count once at the end: reporting each photo would show the checkbox a "partly selected" day
        // half-way through, which it would write back.
        _changingDay = true;
        try
        {
            foreach (var p in Photos) p.IsSelected = selected;
        }
        finally
        {
            _changingDay = false;
        }
        Recount();
    }

    partial void OnSelectedCountChanged(int value) => OnPropertyChanged(nameof(IsAllSelected));

    private void OnPhotoChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PhotoItem.IsSelected) && !_changingDay) Recount();
    }

    private void Recount() => SelectedCount = Photos.Count(p => p.IsSelected);
}
