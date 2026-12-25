using SatisfactoryLedger.Catalog.Contracts;

namespace SatisfactoryLedger.World.Snapshots;

internal sealed record DronePortDocument(
    string Id,
    decimal TripEnergyMegajoules,
    decimal TripEnergyPerMetreMegajoules,
    IReadOnlyDictionary<string, decimal> Fuels,
    IReadOnlyDictionary<string, decimal>? FuelMetresPerSecond = null)
{
    public static DronePortDocument From(CatalogDronePort port, IReadOnlySet<string> fuelsHeld)
    {
        CatalogDroneFuel[] held = [.. port.Fuels.Where(fuel => fuelsHeld.Contains(fuel.Fuel)).OrderBy(fuel => fuel.Fuel, StringComparer.Ordinal)];
        return new DronePortDocument(
            port.Id,
            port.TripEnergyMegajoules,
            port.TripEnergyPerMetreMegajoules,
            held.ToDictionary(fuel => fuel.Fuel, fuel => fuel.EnergyMegajoules, StringComparer.Ordinal),
            held.Where(fuel => fuel.MetresPerSecond is not null).ToDictionary(fuel => fuel.Fuel, fuel => fuel.MetresPerSecond!.Value, StringComparer.Ordinal));
    }
}