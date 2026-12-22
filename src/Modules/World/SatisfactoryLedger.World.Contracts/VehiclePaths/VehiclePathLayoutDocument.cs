namespace SatisfactoryLedger.World.Contracts.VehiclePaths;

public sealed record VehiclePathLayoutDocument(IReadOnlyList<VehiclePathDocument> Paths, IReadOnlyList<VehicleDocument> Vehicles);
