namespace SatisfactoryLedger.World.Vehicles;

internal sealed record FuelStopResponse(string Fuel, double NeededPerMinute, double CouldBringPerMinute, IReadOnlyList<FuelShareResponse> Shares);
