namespace SatisfactoryLedger.World.Domain.VehiclePaths;

public sealed record StationRecord(BuildableId Vehicle, decimal FuelPerDock, decimal SecondsBetweenDocks, bool EverRefuelled);
