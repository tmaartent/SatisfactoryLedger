namespace SatisfactoryLedger.World.Contracts.VehiclePaths;

public sealed record StationRecordDocument(string Vehicle, decimal FuelPerDock, decimal SecondsBetweenDocks, bool EverRefuelled);
