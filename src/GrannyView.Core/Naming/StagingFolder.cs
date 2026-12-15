namespace GrannyView.Core.Naming;

/// <summary>
/// Helpers for the temporary folder a camera import lands in. The Windows import service may put files in
/// sub-folders of it, so files are looked up anywhere below it, and anything left is moved flat into the
/// day folder (never overwriting) before the temporary folder is removed.
/// </summary>
public static class StagingFolder
{
    private static readonly EnumerationOptions Deep = new() { RecurseSubdirectories = true, IgnoreInaccessible = true };

    /// <summary>Full path of <paramref name="fileName"/> anywhere under <paramref name="staging"/>, or null.</summary>
    public static string? Find(string staging, string fileName)
    {
        if (!Directory.Exists(staging)) return null;
        var direct = Path.Combine(staging, fileName);
        if (File.Exists(direct)) return direct;
        return Directory.EnumerateFiles(staging, fileName, Deep).FirstOrDefault();
    }

    /// <summary>Moves every file under <paramref name="staging"/> into <paramref name="destinationFolder"/>, then removes it.</summary>
    public static IReadOnlyList<string> FlattenInto(string staging, string destinationFolder)
    {
        var moved = new List<string>();
        if (!Directory.Exists(staging)) return moved;
        foreach (var file in Directory.EnumerateFiles(staging, "*", Deep).ToList())
        {
            var target = DestinationPlanner.UniquePath(destinationFolder, Path.GetFileName(file), File.Exists);
            File.Move(file, target, overwrite: false);
            moved.Add(target);
        }
        if (!Directory.EnumerateFiles(staging, "*", Deep).Any()) Directory.Delete(staging, recursive: true);
        return moved;
    }
}
