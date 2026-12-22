using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.VehiclePaths;

using Rails = SatisfactoryLedger.World.Domain.Rails;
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
                [.. path.Curve.Select(point => new Rails.CurvePoint(Metres(point.Location), Metres(point.ArriveTangent), Metres(point.LeaveTangent)))])),
        ],
        [
            .. document.Stations.Select(station => new TruckStation(
                BuildableId.Of(station.Id),
                station.Name,
                BuildableId.Of(station.DockingNode),
                station.Unloads,
                station.Fluid,
                Metres(station.Place))
            {
                Records = [.. (station.Records ?? []).Select(record => new StationRecord(BuildableId.Of(record.Vehicle), record.FuelPerDock, record.SecondsBetweenDocks, record.EverRefuelled))],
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
            }),
        ]);
    }

    private static Rails.PointInMetres Metres(Contracts.Rails.PositionDocument position) => new(
        position.X / Rails.PointInMetres.CentimetresPerMetre,
        position.Y / Rails.PointInMetres.CentimetresPerMetre,
        position.Z / Rails.PointInMetres.CentimetresPerMetre);
}
