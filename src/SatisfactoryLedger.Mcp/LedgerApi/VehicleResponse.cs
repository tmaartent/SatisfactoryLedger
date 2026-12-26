namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed record VehicleResponse(
    string Id,
    string Type,
    string Name,
    string? Error,
    string? Fuel,
    IReadOnlyList<VehicleStopResponse> Stops,
    IReadOnlyList<VehicleLegResponse> Legs,
    double? RoundTripSeconds,
    IReadOnlyList<string> RefuelsAt,
    IReadOnlyList<VehicleRiskResponse> Risks);
