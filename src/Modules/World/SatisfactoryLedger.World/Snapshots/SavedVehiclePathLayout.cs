using SatisfactoryLedger.World.Domain.VehiclePaths;
using SatisfactoryLedger.World.Results;
using SatisfactoryLedger.World.SaveFile;

using RailWire = SatisfactoryLedger.World.Contracts.Rails;
using Wire = SatisfactoryLedger.World.Contracts.VehiclePaths;

namespace SatisfactoryLedger.World.Snapshots;

internal static class SavedVehiclePathLayout
{
    private const int DecimalsOfAFloatInMetres = 5;

    private const int DecimalsOfACentimetreFraction = 2;

    private const int DecimalsOfARecord = 12;

    public static Wire.VehiclePathLayoutDocument From(SavedVehiclePaths saved)
    {
        ArgumentNullException.ThrowIfNull(saved);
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
                    [
                        .. path.Curve.Select(point => new RailWire.CurvePointDocument(
                            Centimetres(point.Location), Centimetres(point.ArriveTangent), Centimetres(point.LeaveTangent))),
                    ])),
            ],
            [
                .. saved.Stations.Select(station => new Wire.TruckStationDocument(
                    station.Id.Id,
                    station.Name,
                    station.DockingNode.Id,
                    station.Unloads,
                    station.Fluid,
                    Centimetres(station.Place),
                    [
                        .. station.Records.Select(record => new Wire.StationRecordDocument(
                            record.Vehicle.Id,
                            Math.Round(record.FuelPerDock, DecimalsOfARecord),
                            Math.Round(record.SecondsBetweenDocks, DecimalsOfARecord),
                            record.EverRefuelled)),
                    ])),
            ],
            [
                .. saved.Vehicles.Select(vehicle => new Wire.VehicleDocument(
                    vehicle.Id.Id, vehicle.Type.As<Wire.VehicleType>(), vehicle.Name, [.. vehicle.Stops.Select(stop => stop.Id)], vehicle.Error, vehicle.Fuel?.Id)),
            ]);
    }

    private static RailWire.PositionDocument Centimetres(Domain.Rails.PointInMetres point) => new(
        Math.Round(point.X * Domain.Rails.PointInMetres.CentimetresPerMetre, DecimalsOfACentimetreFraction),
        Math.Round(point.Y * Domain.Rails.PointInMetres.CentimetresPerMetre, DecimalsOfACentimetreFraction),
        Math.Round(point.Z * Domain.Rails.PointInMetres.CentimetresPerMetre, DecimalsOfACentimetreFraction));
}
