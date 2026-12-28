using SatisfactoryLedger.World.Contracts.VehiclePaths;

namespace SatisfactoryLedger.World.Vehicles;

internal sealed record VehicleResponse(
    string Id,
    VehicleType Type,
    string TypeName,
    string Name,
    string? Error,
    string? Fuel,
    IReadOnlyList<VehicleStopResponse> Stops,
    IReadOnlyList<VehicleLegResponse> Legs,
    double? RouteLengthMetres,
    double? RoundTripSeconds,
    IReadOnlyList<VehicleStopResponse> RefuelsAt,
    IReadOnlyList<int> RiskIndexes);
