using GrannyView.Core.Editing;
using GrannyView.Core.History;
using GrannyView.Core.Naming;
using GrannyView.Core.Photos;
using GrannyView.Core.Sources;

namespace GrannyView.Core.Sync;

/// <summary>Copies selected photos into today's folder, records them, and applies edits (design §6.6).</summary>
public sealed class SyncService
{
    private readonly ImportHistory _history;
    private readonly IEditRenderer _renderer;
    private readonly Func<DateTime> _now;

    public SyncService(ImportHistory history, IEditRenderer renderer, Func<DateTime> now)
    {
        _history = history;
        _renderer = renderer;
        _now = now;
    }

    /// <summary>Photos not copied before. Unticked photos are never recorded, so they come back.</summary>
    public IReadOnlyList<PhotoItem> OnlyNew(IEnumerable<PhotoItem> found) =>
        found.Where(p => !_history.Contains(p.Key)).ToList();

    public async Task<SyncResult> SyncAsync(
        IImportSource source,
        IReadOnlyList<PhotoItem> selected,
        string syncRoot,
        IProgress<SyncProgress> progress,
        CancellationToken ct)
    {
        var dayFolder = DestinationPlanner.DayFolder(syncRoot, _now());
        if (!TryPrepare(syncRoot, dayFolder))
            return new SyncResult(SyncOutcome.DestinationUnavailable, 0, [], dayFolder);

        // Never copy a photo twice, even if a stale session is synced again.
        selected = OnlyNew(selected);
        var saved = new List<ImportedFile>();
        var skipped = new List<ImportedFile>();
        var total = selected.Count;
        var bytesTotal = selected.Sum(p => p.SizeBytes);
        long bytesDone = 0;

        var onEach = new Inline<ImportedFile>(file =>
        {
            if (file.Succeeded)
            {
                _history.Record(file.Photo.Key, file.DestinationPath!);
                saved.Add(file);
            }
            else
            {
                skipped.Add(file);
            }
            bytesDone += file.Photo.SizeBytes;
            progress.Report(new SyncProgress(saved.Count + skipped.Count, total, bytesDone, bytesTotal, file.Photo));
        });

        var outcome = SyncOutcome.Completed;
        try
        {
            await source.ImportAsync(selected, dayFolder, onEach, ct);
        }
        catch (OperationCanceledException)
        {
            outcome = SyncOutcome.Cancelled;
        }
        catch (SourceDisconnectedException)
        {
            outcome = SyncOutcome.SourceLost;
        }
        catch (Exception)
        {
            // Anything unexpected from the device: keep what was copied and report it honestly.
            outcome = SyncOutcome.Failed;
        }

        // Edits are rendered from our own fresh copies, so the card is never touched.
        foreach (var file in saved.Where(f => f.Photo.HasEdit))
        {
            var error = await ApplyEditAsync(file, dayFolder);
            if (error is not null) skipped.Add(file with { Error = error });
        }

        return new SyncResult(outcome, saved.Count, skipped, dayFolder);
    }

    private static bool TryPrepare(string syncRoot, string dayFolder)
    {
        try
        {
            if (!Directory.Exists(syncRoot))
            {
                var parent = Path.GetDirectoryName(Path.GetFullPath(syncRoot));
                if (parent is null || !Directory.Exists(parent)) return false;
            }
            Directory.CreateDirectory(dayFolder);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return false;
        }
    }

    private async Task<string?> ApplyEditAsync(ImportedFile file, string dayFolder)
    {
        var copy = file.DestinationPath!;
        var recipe = file.Photo.Edit!;
        var mode = EditOutputs.AllowedModes(file.Photo.FileName).Contains(file.Photo.EditMode)
            ? file.Photo.EditMode
            : EditSaveMode.Copy;
        try
        {
            if (mode == EditSaveMode.Replace)
            {
                // Replacing our own just-made copy, never a file that was there before.
                var tmp = copy + ".edit.tmp";
                try
                {
                    await _renderer.RenderAsync(copy, recipe, tmp, CancellationToken.None);
                    File.Move(tmp, copy, overwrite: true);
                }
                finally
                {
                    if (File.Exists(tmp)) File.Delete(tmp);
                }
            }
            else
            {
                var target = DestinationPlanner.UniquePath(dayFolder, EditOutputs.EditedFileName(file.Photo.FileName), File.Exists);
                await _renderer.RenderAsync(copy, recipe, target, CancellationToken.None);
            }
            return null;
        }
        catch (Exception ex)
        {
            // Any render failure keeps the original copy; the photo is listed as not edited.
            return "edit not applied: " + ex.Message;
        }
    }

    /// <summary>Reports synchronously on the calling thread (unlike <see cref="Progress{T}"/>).</summary>
    private sealed class Inline<T>(Action<T> report) : IProgress<T>
    {
        public void Report(T value) => report(value);
    }
}
