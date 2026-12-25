using SatisfactoryLedger.SharedKernel;

namespace SatisfactoryLedger.World.Domain.Drones;

public sealed record DroneRoute(BuildableId Paired, decimal DistanceMetres, decimal? LatestTripSeconds)
{
    public decimal DistanceMetres { get; } = DistanceMetres >= 0 ? DistanceMetres : throw new ArgumentOutOfRangeException(nameof(DistanceMetres), DistanceMetres, "A distance isn't negative");

    public decimal? LatestTripSeconds { get; } = LatestTripSeconds is null or > 0 ? LatestTripSeconds : throw new ArgumentOutOfRangeException(nameof(LatestTripSeconds), LatestTripSeconds, "A trip takes time");

    public decimal TripEnergy(DroneTripCost cost)
    {
        ArgumentNullException.ThrowIfNull(cost);
        return cost.FixedMegajoules + cost.PerMetreMegajoules * 2 * DistanceMetres;
    }

    public Rate? FuelPerMinute(DroneTripCost cost, decimal fuelEnergyMegajoules)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(fuelEnergyMegajoules);
        return LatestTripSeconds is { } seconds ? Rate.FromRecipe(TripEnergy(cost), seconds * fuelEnergyMegajoules) : null;
    }
}
