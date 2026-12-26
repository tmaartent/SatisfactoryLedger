namespace SatisfactoryLedger.World.Contracts.VehiclePaths;

public sealed record VehicleLegResult(VehicleStopResult From, VehicleStopResult To, IReadOnlyList<string> Paths, double? LengthMetres, VehicleLegProblem? Problem);
