namespace SatisfactoryLedger.World.Contracts.VehiclePaths;

public sealed record VehicleLegResult(IReadOnlyList<string> Paths, double? LengthMetres, VehicleLegProblem? Problem);
