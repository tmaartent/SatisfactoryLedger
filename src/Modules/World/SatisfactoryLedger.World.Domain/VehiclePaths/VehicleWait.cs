namespace SatisfactoryLedger.World.Domain.VehiclePaths;

public sealed record VehicleWait(BuildableId Stop, IReadOnlyList<BuildableId> Vehicles);
