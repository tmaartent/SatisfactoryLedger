namespace SatisfactoryLedger.World.Contracts.VehiclePaths;

public sealed record VehicleWaitResult(VehicleStopResult Stop, IReadOnlyList<string> Vehicles);
