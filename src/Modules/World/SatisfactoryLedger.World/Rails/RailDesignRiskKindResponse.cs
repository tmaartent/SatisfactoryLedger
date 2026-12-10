using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.Rails;

internal sealed record RailDesignRiskKindResponse(
    RailDesignRiskKind Kind,
    string Title,
    string Summary,
    string Source,
    string SourceUrl,
    RailDesignRiskOrder Order,
    int Count,
    bool Checked,
    string? NotCheckedBecause);
