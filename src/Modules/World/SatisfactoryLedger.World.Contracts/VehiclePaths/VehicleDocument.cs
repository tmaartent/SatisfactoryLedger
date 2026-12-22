namespace SatisfactoryLedger.World.Contracts.VehiclePaths;

public sealed record VehicleDocument(string Id, VehicleType Type, string Name, IReadOnlyList<string> Stops);
