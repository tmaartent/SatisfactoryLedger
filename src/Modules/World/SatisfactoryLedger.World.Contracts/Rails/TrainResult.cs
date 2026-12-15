namespace SatisfactoryLedger.World.Contracts.Rails;

public sealed record TrainResult(
    string Id,
    string Name,
    double Length,
    bool TwoHeaded,
    IReadOnlyList<VehicleDocument> Vehicles,
    IReadOnlyList<StopResult?> Stops,
    IReadOnlyList<LegResult> Legs,
    IReadOnlyList<UnpredictableLegResult> UnpredictableLegs,
    IReadOnlyList<TrainRiskResult> Risks,
    IReadOnlyList<TrainStandingResult> AfterPathBlocks,
    IReadOnlyList<TrainStandingResult> InPassingLanes);
