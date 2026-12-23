namespace SatisfactoryLedger.World.Contracts.VehiclePaths;

public sealed record FuelStopResult(string Fuel, string NeededPerMinute, double CouldBringPerMinute, IReadOnlyList<FuelShareResult> Shares);
