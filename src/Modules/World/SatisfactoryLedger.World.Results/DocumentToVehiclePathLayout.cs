using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.VehiclePaths;

using Wire = SatisfactoryLedger.World.Contracts.VehiclePaths;

namespace SatisfactoryLedger.World.Results;

public static class DocumentToVehiclePathLayout
{
    public static VehiclePathLayout LayoutOf(Wire.VehiclePathLayoutDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        return new(
        [
            .. document.Paths.Select(path => new VehiclePath(
                BuildableId.Of(path.Id),
                path.Type.As<VehiclePathType>(),
                BuildableId.Of(path.Start),
                BuildableId.Of(path.End),
                [.. path.Verdicts.Select(verdict => new PathVerdict(verdict.For.As<VehicleType>(), verdict.Verdict, verdict.VirtualLengthMetres))],
                [.. path.Overlaps.Select(overlap => new BlockOverlap(overlap.Block, new PathBlock(BuildableId.Of(overlap.With), overlap.WithBlock)))],
                path.Legacy,
                [.. path.Curve.Select(DocumentToLayout.CurvePointOf)],
                path.BlockCount)),
        ],
        [
            .. document.Stations.Select(station => new TruckStation(
                BuildableId.Of(station.Id),
                station.Name,
                BuildableId.Of(station.DockingNode),
                station.Unloads,
                station.Fluid,
                DocumentToLayout.Metres(station.Place))
            {
                Records = [.. (station.Records ?? []).Select(record => new StationRecord(BuildableId.Of(record.Vehicle), record.FuelPerDock, record.SecondsBetweenDocks, record.EverRefuelled))],
                ClassName = station.ClassName,
                Yaw = station.Yaw,
                Fuel = station.Fuel is { } fuel ? new StationFuel([.. fuel.InSlot.Select(ItemId.Of)], fuel.Belt is { } belt ? BuildableId.Of(belt) : null) : null,
                CanRefuel = station.CanRefuel,
            }),
        ],
        [
            .. document.Vehicles.Select(vehicle => new Vehicle(
                BuildableId.Of(vehicle.Id),
                vehicle.Type.As<VehicleType>(),
                vehicle.Name,
                [.. vehicle.Stops.Select(BuildableId.Of)])
            {
                Error = vehicle.Error,
                Fuel = vehicle.Fuel is { } fuel ? ItemId.Of(fuel) : null,
                SavedPlace = vehicle.SavedPlace is { } stood ? new SavedPlace(DocumentToLayout.Metres(stood.Place), stood.Yaw) : null,
            }),
        ])
        {
            FuelMegajoules = (document.FuelMegajoules ?? new Dictionary<string, decimal>()).ToDictionary(fuel => ItemId.Of(fuel.Key), fuel => fuel.Value),
        };
    }
}
