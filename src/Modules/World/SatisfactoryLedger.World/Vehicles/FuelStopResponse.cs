namespace SatisfactoryLedger.World.Vehicles;

internal sealed record FuelStopResponse(string Fuel, IReadOnlyList<FuelShareResponse> Shares);
