namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed record TrainResponse(
    string Id,
    string Name,
    double Length,
    bool TwoHeaded,
    IReadOnlyList<CarResponse> Cars,
    IReadOnlyList<TimetableStopResponse> Stops,
    IReadOnlyList<LegResponse> Legs,
    IReadOnlyList<UnpredictableLegResponse> UnpredictableLegs,
    IReadOnlyList<TrainRiskResponse> Risks);
