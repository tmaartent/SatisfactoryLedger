using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.Rails;

internal sealed record TrainRiskKindResponse(
    TrainRiskKind Kind,
    string Title,
    string Summary,
    string Source,
    string SourceUrl,
    TrainRiskOrder Order,
    bool Checked,
    string? NotCheckedBecause);
