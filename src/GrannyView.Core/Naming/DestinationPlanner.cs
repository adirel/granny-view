using System.Globalization;

namespace GrannyView.Core.Naming;

/// <summary>Decides where synced photos land: one folder per import day, never overwriting.</summary>
public static class DestinationPlanner
{
    /// <summary>Returns <c>syncRoot\yyyy-MM-dd</c> for the given moment.</summary>
    public static string DayFolder(string syncRoot, DateTime now) =>
        Path.Combine(syncRoot, now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));

    /// <summary>
    /// Returns a path in <paramref name="folder"/> for <paramref name="fileName"/> that does not exist yet,
    /// adding " (2)", " (3)"… before the extension when needed.
    /// </summary>
    public static string UniquePath(string folder, string fileName, Func<string, bool> exists)
    {
        var candidate = Path.Combine(folder, fileName);
        if (!exists(candidate)) return candidate;

        var stem = Path.GetFileNameWithoutExtension(fileName);
        var ext = Path.GetExtension(fileName);
        for (var n = 2; ; n++)
        {
            candidate = Path.Combine(folder, $"{stem} ({n}){ext}");
            if (!exists(candidate)) return candidate;
        }
    }
}
