namespace SatisfactoryLedger.World.Contracts.VehiclePaths;

public sealed record VehicleResult(
    string Id,
    VehicleType Type,
    string Name,
    string? Error,
    string? Fuel,
    IReadOnlyList<VehicleStopResult> Stops,
    IReadOnlyList<VehicleLegResult> Legs,
    double? RouteLengthMetres,
    decimal? RoundTripSeconds,
    IReadOnlyList<string> RefuelsAt,
    IReadOnlyList<int> RiskIndexes,
    int RiskCount);
