namespace GrannyView.Core.Sources;

/// <summary>What to read after a resolve: card drives (by root path) and/or import-service sources (by id).</summary>
public sealed record SourcePlan(IReadOnlyList<string> Drives, IReadOnlyList<string> ImportIds)
{
    /// <summary>
    /// A card with a drive letter is always read from its files: much faster than the import service, and
    /// thumbnails come straight from the photos. The import service often lists that same card (as "Camera"),
    /// so when it reports something new while card drives are present, the drives are read instead. The import
    /// service is used only when no card drive is present (a camera or phone without a drive letter).
    /// </summary>
    public static SourcePlan Choose(IReadOnlyList<string> newImportIds, IReadOnlyList<string> presentDrives, IReadOnlyList<string> newDrives)
    {
        if (newDrives.Count > 0) return new(newDrives, []);
        if (newImportIds.Count == 0) return new([], []);
        return presentDrives.Count > 0 ? new(presentDrives, []) : new([], newImportIds);
    }
}
