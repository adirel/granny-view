using GrannyView.Core.Sources;
using Windows.Media.Import;

namespace GrannyView.Services;

/// <summary>Finds import sources that appeared since the last call (design §6.2).</summary>
public sealed class SourceResolver
{
    private readonly HashSet<string> _seenImportIds = new();
    private readonly HashSet<string> _seenDrives = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Marks everything connected right now as already seen (called at app start).</summary>
    public async Task PrimeAsync()
    {
        foreach (var s in await SafeFindAllAsync()) _seenImportIds.Add(s.Id);
        foreach (var d in RemovableDrivesWithDcim()) _seenDrives.Add(d.Name);
    }

    /// <summary>Treats everything connected as new again (AutoPlay asked us to look at the card now).</summary>
    public void ForgetSeen()
    {
        _seenImportIds.Clear();
        _seenDrives.Clear();
    }

    public async Task<IReadOnlyList<IImportSource>> ResolveNewAsync()
    {
        var result = new List<IImportSource>();
        var current = await SafeFindAllAsync();
        _seenImportIds.IntersectWith(current.Select(s => s.Id));
        foreach (var s in current)
            if (_seenImportIds.Add(s.Id)) result.Add(new WindowsImportSource(s));

        var drives = RemovableDrivesWithDcim().ToList();
        _seenDrives.IntersectWith(drives.Select(d => d.Name));
        foreach (var d in drives)
        {
            if (!_seenDrives.Add(d.Name)) continue;
            // Fallback: the import service did not report anything new, but a card with DCIM appeared.
            if (result.Count == 0) result.Add(CreateFolderSource(d));
        }
        return result;
    }

    private static IImportSource CreateFolderSource(DriveInfo drive) =>
        new FolderScanSource(drive.RootDirectory.FullName,
            string.IsNullOrWhiteSpace(drive.VolumeLabel) ? drive.Name.TrimEnd('\\') : drive.VolumeLabel);

    private static IEnumerable<DriveInfo> RemovableDrivesWithDcim() =>
        DriveInfo.GetDrives().Where(d =>
        {
            try { return d.DriveType == DriveType.Removable && d.IsReady && Directory.Exists(Path.Combine(d.RootDirectory.FullName, "DCIM")); }
            catch (IOException) { return false; }
        });

    private static async Task<IReadOnlyList<PhotoImportSource>> SafeFindAllAsync()
    {
        try
        {
            if (!await PhotoImportManager.IsSupportedAsync()) return [];
            return await PhotoImportManager.FindAllSourcesAsync();
        }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException or UnauthorizedAccessException)
        {
            CrashLog.Write(ex);
            return [];
        }
    }
}
