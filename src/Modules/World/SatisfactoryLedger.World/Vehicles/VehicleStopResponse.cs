namespace SatisfactoryLedger.World.Vehicles;

internal sealed record VehicleStopResponse(string Node, string? Station, string? Name, bool? Fluid);
