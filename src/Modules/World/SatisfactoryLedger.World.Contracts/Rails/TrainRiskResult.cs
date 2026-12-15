namespace SatisfactoryLedger.World.Contracts.Rails;

public sealed record TrainRiskResult(
    TrainRiskKind Kind,
    IReadOnlyList<string> Trains,
    StopResult? From,
    StopResult? To,
    TrainRiskSite Site,
    string SitsAt,
    IReadOnlyList<string> Tracks,
    PointResult? Position,
    IReadOnlyList<RiskNumberResult> Numbers,
    IReadOnlyList<string> HeldUp);
