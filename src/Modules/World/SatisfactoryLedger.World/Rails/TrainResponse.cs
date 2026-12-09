namespace SatisfactoryLedger.World.Rails;

internal sealed record TrainResponse(
    string Id,
    string Name,
    double Length,
    bool TwoHeaded,
    IReadOnlyList<VehicleResponse> Vehicles,
    IReadOnlyList<StopResponse> Stops,
    IReadOnlyList<LegResponse> Legs,
    IReadOnlyList<UnpredictableLegResponse> UnpredictableLegs);
