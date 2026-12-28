using SatisfactoryLedger.World.Contracts.VehiclePaths;

namespace SatisfactoryLedger.World.Vehicles;

internal sealed record VehicleLegResponse(
    VehicleStopResponse From,
    VehicleStopResponse To,
    IReadOnlyList<string> Paths,
    double? LengthMetres,
    VehicleLegProblem? Problem,
    string? ProblemText);
