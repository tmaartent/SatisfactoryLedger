using SatisfactoryLedger.World.Domain.VehiclePaths;

namespace SatisfactoryLedger.World.SaveFile;

public sealed record SavedVehiclePaths(IReadOnlyList<VehiclePath> Paths, IReadOnlyList<TruckStation> Stations, IReadOnlyList<Vehicle> Vehicles)
{
    public static SavedVehiclePaths None { get; } = new([], [], []);
}
