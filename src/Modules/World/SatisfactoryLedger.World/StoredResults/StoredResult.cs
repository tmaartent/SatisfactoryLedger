using SatisfactoryLedger.World.Analysis;

namespace SatisfactoryLedger.World.StoredResults;

internal sealed class StoredResult
{
    public required Guid SnapshotId { get; init; }

    public required ResultKind Kind { get; init; }

    public AnalysisStatus Status { get; set; }

    public int Version { get; set; }

    public DateTimeOffset? ComputedAt { get; set; }

    public TimeSpan? Duration { get; set; }

    public string? Error { get; set; }

    public string? Content { get; set; }

    public bool IsCurrent => Status == AnalysisStatus.Ready && Version == Kind.CurrentVersion();

    public static StoredResult PendingFor(Guid snapshotId, ResultKind kind) =>
        new() { SnapshotId = snapshotId, Kind = kind, Status = AnalysisStatus.Pending };
}
