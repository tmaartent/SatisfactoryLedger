namespace SatisfactoryLedger.World.Map;

internal sealed record MapVehiclePaths(
    IReadOnlyList<MapVehiclePath> Paths,
    IReadOnlyList<MapTruckStation> TruckStations,
    IReadOnlyList<MapVehicle> Vehicles,
    bool HoldsSavedPlaces);
