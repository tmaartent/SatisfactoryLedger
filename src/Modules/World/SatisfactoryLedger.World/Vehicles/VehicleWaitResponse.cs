namespace SatisfactoryLedger.World.Vehicles;

internal sealed record VehicleWaitResponse(VehicleStopResponse Stop, IReadOnlyList<string> Vehicles);
