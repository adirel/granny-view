using GrannyView.Core.Sources;
using Windows.Media.Import;

namespace GrannyView.Services;

/// <summary>Finds import sources that appeared since the last call (design §6.2).</summary>
public sealed class SourceResolver
{
    // Each resolve records what is connected, so a card that was removed counts as new when it comes back.
    private readonly PresenceTracker _importIds = new();
    private readonly PresenceTracker _drives = new();

    /// <summary>Marks everything connected right now as already seen (called when Windows starts the app).</summary>
    public async Task PrimeAsync()
    {
        _importIds.Prime((await SafeFindAllAsync()).Select(s => s.Id));
        _drives.Prime(RemovableDrivesWithDcim().Select(d => d.Name));
    }

    /// <summary>Treats everything connected as new again (the user or AutoPlay asked us to look now).</summary>
    public void ForgetSeen()
    {
        _importIds.Forget();
        _drives.Forget();
    }

    /// <summary>Root paths of removable drives that hold photos (a DCIM folder); used by the drive poll.</summary>
    public static IReadOnlyList<string> PhotoCardDrives() => RemovableDrivesWithDcim().Select(d => d.Name).ToList();

    public async Task<IReadOnlyList<IImportSource>> ResolveNewAsync()
    {
        var result = new List<IImportSource>();
        var current = await SafeFindAllAsync();
        var newIds = _importIds.Update(current.Select(s => s.Id)).ToHashSet();

        var drives = RemovableDrivesWithDcim().ToList();
        var newDrives = _drives.Update(drives.Select(d => d.Name)).ToHashSet(StringComparer.OrdinalIgnoreCase);

        // Card drives are read from their files; the import service only for cameras without a drive letter.
        var plan = SourcePlan.Choose([.. newIds], [.. drives.Select(d => d.Name)], [.. newDrives]);
        foreach (var d in drives)
            if (plan.Drives.Contains(d.Name, StringComparer.OrdinalIgnoreCase)) result.Add(CreateFolderSource(d));
        foreach (var s in current)
            if (plan.ImportIds.Contains(s.Id)) result.Add(new WindowsImportSource(s));

        DetectionLog.Note($"resolve: import service sees [{string.Join(", ", current.Select(s => s.DisplayName))}], " +
                          $"photo cards [{string.Join(", ", drives.Select(d => d.Name))}] -> new: [{string.Join(", ", result.Select(r => r.DisplayName))}]");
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
