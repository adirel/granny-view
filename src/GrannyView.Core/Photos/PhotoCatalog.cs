using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace GrannyView.Core.Photos;

/// <summary>
/// The photos shown in the grid: newest day first, newest photo first, all selected (design §6.3).
/// Keeps <see cref="SelectedCount"/> current as tiles are toggled.
/// </summary>
public sealed partial class PhotoCatalog : ObservableObject
{
    private readonly List<PhotoItem> _all;

    public PhotoCatalog(IEnumerable<PhotoItem> photos)
    {
        _all = photos.OrderByDescending(p => p.DateTaken).ToList();
        Groups = _all
            .GroupBy(p => DateOnly.FromDateTime(p.DateTaken))
            .Select(g => new PhotoDayGroup(g.Key, g.ToList()))
            .ToList();
        foreach (var p in _all) p.PropertyChanged += OnPhotoChanged;
        Recount();
    }

    public IReadOnlyList<PhotoDayGroup> Groups { get; }

    public IReadOnlyList<PhotoItem> All => _all;

    [ObservableProperty]
    public partial int SelectedCount { get; private set; }

    public IReadOnlyList<PhotoItem> Selected => _all.Where(p => p.IsSelected).ToList();

    public void SelectAll() => SetAll(true);

    public void UnselectAll() => SetAll(false);

    public void SetSelected(PhotoItem photo, bool selected) => photo.IsSelected = selected;

    private void SetAll(bool selected)
    {
        foreach (var p in _all) p.IsSelected = selected;
    }

    private void OnPhotoChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is not PhotoItem photo) return;
        if (e.PropertyName == nameof(PhotoItem.Edit) && photo.HasEdit) photo.IsSelected = true;
        if (e.PropertyName == nameof(PhotoItem.IsSelected)) Recount();
    }

    private void Recount() => SelectedCount = _all.Count(p => p.IsSelected);
}
