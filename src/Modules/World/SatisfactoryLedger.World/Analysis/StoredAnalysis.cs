using SatisfactoryLedger.World.Contracts.Analysis;
namespace SatisfactoryLedger.World.Analysis;

internal sealed class StoredAnalysis
{
    public required Guid SnapshotId { get; init; }

    public AnalysisStatus Status { get; set; }

    public int Version { get; set; }

    public DateTimeOffset? ComputedAt { get; set; }

    public TimeSpan? Duration { get; set; }

    public string? Error { get; set; }

    public string? Content { get; set; }

    public bool IsCurrent => Status == AnalysisStatus.Ready && Version == AnalysisDocument.CurrentVersion;

    public static StoredAnalysis PendingFor(Guid snapshotId) => new() { SnapshotId = snapshotId, Status = AnalysisStatus.Pending };
}