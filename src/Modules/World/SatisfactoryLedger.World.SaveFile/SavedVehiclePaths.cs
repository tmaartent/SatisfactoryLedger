using SatisfactoryLedger.World.Domain.VehiclePaths;

namespace SatisfactoryLedger.World.SaveFile;

public sealed record SavedVehiclePaths(IReadOnlyList<VehiclePath> Paths, IReadOnlyList<Vehicle> Vehicles)
{
    public static SavedVehiclePaths None { get; } = new([], []);
}
