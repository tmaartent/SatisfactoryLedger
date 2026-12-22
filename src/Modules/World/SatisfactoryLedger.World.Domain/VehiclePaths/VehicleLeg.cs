namespace SatisfactoryLedger.World.Domain.VehiclePaths;

public sealed record VehicleLeg(BuildableId From, BuildableId To, IReadOnlyList<VehiclePath> Paths, double LengthMetres, VehicleLegProblem? Problem);
