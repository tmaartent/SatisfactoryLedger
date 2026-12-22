namespace SatisfactoryLedger.World.Domain.VehiclePaths;

public sealed record VehicleLeg(IReadOnlyList<VehiclePath> Paths, double LengthMetres, VehicleLegProblem? Problem);
