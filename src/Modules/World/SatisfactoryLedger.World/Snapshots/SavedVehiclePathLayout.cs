using SatisfactoryLedger.Catalog.Contracts;
using SatisfactoryLedger.World.Domain.VehiclePaths;
using SatisfactoryLedger.World.Results;
using SatisfactoryLedger.World.SaveFile;

using Wire = SatisfactoryLedger.World.Contracts.VehiclePaths;

namespace SatisfactoryLedger.World.Snapshots;

internal static class SavedVehiclePathLayout
{
    private const int DecimalsOfAFloatInMetres = 5;

    private const int DecimalsOfARecord = 12;

    private const int DecimalsOfAYaw = 2;

    public static HashSet<string> FuelsOf(SavedVehiclePaths saved)
    {
        ArgumentNullException.ThrowIfNull(saved);
        return [.. saved.Vehicles.Select(vehicle => vehicle.Fuel?.Id).OfType<string>()];
    }

    public static Wire.VehiclePathLayoutDocument From(SavedVehiclePaths saved, IReadOnlyCollection<CatalogItem> items)
    {
        ArgumentNullException.ThrowIfNull(saved);
        HashSet<string> fuels = FuelsOf(saved);
        return new(
            [
                .. saved.Paths.Select(path => new Wire.VehiclePathDocument(
                    path.Id.Id,
                    path.Type.As<Wire.VehiclePathType>(),
                    path.Start.Id,
                    path.End.Id,
                    [.. path.Verdicts.Select(verdict => new Wire.PathVerdictDocument(verdict.For.As<Wire.VehicleType>(), verdict.Verdict, Math.Round(verdict.VirtualLengthMetres, DecimalsOfAFloatInMetres)))],
                    [.. path.Overlaps.Select(overlap => new Wire.BlockOverlapDocument(overlap.Block, overlap.With.Path.Id, overlap.With.Index))],
                    path.Legacy,
                    [.. path.Curve.Select(SavedRailLayout.CurvePointOf)],
                    path.BlockCount)),
            ],
            [
                .. saved.Stations.Select(station => new Wire.TruckStationDocument(
                    station.Id.Id,
                    station.Name,
                    station.DockingNode.Id,
                    station.Unloads,
                    station.Fluid,
                    SavedRailLayout.Centimetres(station.Place),
                    [
                        .. station.Records.Select(record => new Wire.StationRecordDocument(
                            record.Vehicle.Id,
                            Math.Round(record.FuelPerDock, DecimalsOfARecord),
                            Math.Round(record.SecondsBetweenDocks, DecimalsOfARecord),
                            record.EverRefuelled)),
                    ],
                    station.ClassName,
                    station.Yaw is double yaw ? Math.Round(yaw, DecimalsOfAYaw) : null,
                    station.Fuel is { } fuel ? new Wire.StationFuelDocument([.. fuel.InSlot.Select(item => item.Id)], fuel.Belt?.Id) : null)),
            ],
            [
                .. saved.Vehicles.Select(vehicle => new Wire.VehicleDocument(
                    vehicle.Id.Id,
                    vehicle.Type.As<Wire.VehicleType>(),
                    vehicle.Name,
                    [.. vehicle.Stops.Select(stop => stop.Id)],
                    vehicle.Error,
                    vehicle.Fuel?.Id,
                    vehicle.SavedPlace is { } stood ? new Wire.SavedPlaceDocument(SavedRailLayout.Centimetres(stood.Place), Math.Round(stood.Yaw, DecimalsOfAYaw)) : null)),
            ],
            items.Where(item => item.EnergyMegajoules > 0 && fuels.Contains(item.Id))
                .OrderBy(item => item.Id, StringComparer.Ordinal)
                .ToDictionary(item => item.Id, item => item.EnergyMegajoules, StringComparer.Ordinal),
            HoldsSavedPlaces: true);
    }
}
