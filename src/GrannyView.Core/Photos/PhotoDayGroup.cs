namespace GrannyView.Core.Photos;

/// <summary>Photos taken on one day, newest first.</summary>
public sealed record PhotoDayGroup(DateOnly Day, IReadOnlyList<PhotoItem> Photos);
