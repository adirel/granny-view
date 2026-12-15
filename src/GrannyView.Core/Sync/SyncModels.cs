using GrannyView.Core.Photos;

namespace GrannyView.Core.Sync;

/// <summary>Result for one photo: where it was saved, or why it was not.</summary>
public sealed record ImportedFile(PhotoItem Photo, string? DestinationPath, string? Error)
{
    public bool Succeeded => DestinationPath is not null && Error is null;
}

public sealed record SyncProgress(int Done, int Total, long BytesDone, long BytesTotal, PhotoItem? Current);

public enum SyncOutcome { Completed, Cancelled, SourceLost, DestinationUnavailable, Failed }

public sealed record SyncResult(SyncOutcome Outcome, int Saved, IReadOnlyList<ImportedFile> Skipped, string DestinationFolder);
