namespace SatisfactoryLedger.World.Contracts.VehiclePaths;

public sealed record VehiclePathLayoutDocument(
    IReadOnlyList<VehiclePathDocument> Paths,
    IReadOnlyList<TruckStationDocument> Stations,
    IReadOnlyList<VehicleDocument> Vehicles,
    IReadOnlyDictionary<string, decimal>? FuelMegajoules = null,
    bool? HoldsSavedPlaces = null);
