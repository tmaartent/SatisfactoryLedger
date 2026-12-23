using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Map;

internal sealed record WorldMapResponse(
    IReadOnlyList<MapMachine> Machines,
    IReadOnlyList<MapProvider> Providers,
    IReadOnlyList<MapConveyor> Conveyors,
    IReadOnlyList<MapBuilding> Logistics,
    IReadOnlyList<MapBuilding> Consumers,
    IReadOnlyList<FootprintDocument> Footprints,
    MapRails Rails,
    IReadOnlyList<MapVehiclePath> VehiclePaths,
    IReadOnlyList<MapTruckStation> TruckStations,
    IReadOnlyList<MapVehicle> Vehicles,
    bool HoldsSavedPlaces);