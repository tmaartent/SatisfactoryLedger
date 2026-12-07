using SatisfactoryLedger.Catalog.Contracts;

namespace SatisfactoryLedger.World.Snapshots;

internal sealed record DronePortDocument(
    string Id, decimal TripEnergyMegajoules, decimal TripEnergyPerMetreMegajoules, IReadOnlyDictionary<string, decimal> Fuels)
{
    public static DronePortDocument From(CatalogDronePort port, IReadOnlySet<string> fuelsHeld) => new(
        port.Id, port.TripEnergyMegajoules, port.TripEnergyPerMetreMegajoules,
        port.Fuels.Where(fuel => fuelsHeld.Contains(fuel.Fuel)).OrderBy(fuel => fuel.Fuel, StringComparer.Ordinal)
            .ToDictionary(fuel => fuel.Fuel, fuel => fuel.EnergyMegajoules, StringComparer.Ordinal));
}