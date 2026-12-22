namespace SatisfactoryLedger.World.Domain.VehiclePaths;

public sealed record Vehicle(BuildableId Id, VehicleType Type, string Name, IReadOnlyList<BuildableId> Stops);
