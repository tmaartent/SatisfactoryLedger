namespace SatisfactoryLedger.Mcp.Answers;

internal sealed record FindingsSummary(
    string SnapshotId,
    string World,
    DateTimeOffset SavedAt,
    MachineCounts Machines,
    int Bottlenecks,
    int UnusedSupply,
    int UnknownSupply,
    IReadOnlyList<MachineGroup> BelowFullSpeed,
    DesignRisksInBrief DesignRisks);
