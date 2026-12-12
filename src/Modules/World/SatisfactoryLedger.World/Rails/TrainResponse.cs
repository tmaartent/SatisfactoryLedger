namespace SatisfactoryLedger.World.Rails;

internal sealed record TrainResponse(
    string Id,
    string Name,
    double Length,
    bool TwoHeaded,
    IReadOnlyList<VehicleResponse> Vehicles,
    IReadOnlyList<TimetableStopResponse> Stops,
    IReadOnlyList<LegResponse> Legs,
    IReadOnlyList<UnpredictableLegResponse> UnpredictableLegs,
    IReadOnlyList<TrainRiskResponse> Risks,
    int RiskCount,
    IReadOnlyList<TrainStandingResponse> AfterPathBlocks,
    IReadOnlyList<TrainStandingResponse> InPassingLanes);
