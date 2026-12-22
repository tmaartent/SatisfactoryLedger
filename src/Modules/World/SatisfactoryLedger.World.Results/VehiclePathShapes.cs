using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.VehiclePaths;

using Wire = SatisfactoryLedger.World.Contracts.VehiclePaths;

namespace SatisfactoryLedger.World.Results;

public sealed record VehiclePathShapes(IReadOnlyList<VehiclePathShape> Paths, IReadOnlyList<TruckStationShape> TruckStations)
{
    private const int DecimalsOfACentimetre = 2;

    private const int DecimalsOfARate = 4;

    public static VehiclePathShapes Of(Wire.VehiclePathLayoutDocument? document) =>
        document is null ? new VehiclePathShapes([], []) : Of(DocumentToVehiclePathLayout.LayoutOf(document));

    internal static VehiclePathShapes Of(VehiclePathLayout layout)
    {
        List<(VehiclePathNetwork Network, int Number, bool Unused)> networks =
            [.. layout.Networks.Select((network, number) => (network, number, layout.IsUnused(network)))];
        Dictionary<BuildableId, (int Number, bool Unused)> networkOf = networks
            .SelectMany(entry => entry.Network.Paths.Select(path => path.Id).Concat(entry.Network.Stations.Select(station => station.Id))
                .Select(id => (Id: id, Network: (entry.Number, entry.Unused))))
            .ToDictionary(entry => entry.Id, entry => entry.Network);
        IReadOnlyDictionary<BuildableId, FuelBurn> burns = Refuelling.OfTruckStations(layout.Stations, layout.Vehicles);
        HashSet<BuildableId> inIntersections = [.. layout.IntersectionGroups.SelectMany(group => group.Paths)];
        return new VehiclePathShapes(
        [
            .. layout.Paths.Select(path => new VehiclePathShape(
                path.Id.Id,
                path.Type.As<Wire.VehiclePathType>(),
                networkOf[path.Id].Number,
                networkOf[path.Id].Unused,
                path.Legacy,
                inIntersections.Contains(path.Id),
                [.. path.Verdicts.Select(verdict => new Wire.PathVerdictDocument(verdict.For.As<Wire.VehicleType>(), verdict.Verdict, Math.Round(verdict.VirtualLengthMetres, DecimalsOfACentimetre)))],
                [.. path.Curve.Select(point => new CurvePointShape(RailShapes.Answered(point.Location), RailShapes.Answered(point.ArriveTangent), RailShapes.Answered(point.LeaveTangent)))])),
        ],
        [
            .. layout.Stations.Select(station => new TruckStationShape(
                station.Id.Id,
                station.Name,
                RailShapes.Answered(station.Place),
                station.Unloads,
                station.Fluid,
                networkOf[station.Id].Number,
                networkOf[station.Id].Unused,
                burns[station.Id] switch
                {
                    FuelBurn.Known => Wire.StationRefuelling.Known,
                    FuelBurn.NoOneRefuels => Wire.StationRefuelling.NoVehicleRefuels,
                    _ => Wire.StationRefuelling.NotKnown,
                },
                burns[station.Id] is FuelBurn.Known known ? Math.Round(known.PerMinute.ToDouble(), DecimalsOfARate) : null,
                burns[station.Id] is FuelBurn.Known ? FuelAt(station, layout.Vehicles)?.Id : null,
                [.. layout.Vehicles.Where(vehicle => vehicle.Stops.Contains(station.DockingNode)).Select(vehicle => new Wire.StoppingVehicle(vehicle.Name, vehicle.Type.As<Wire.VehicleType>()))])),
        ]);
    }

    private static ItemId? FuelAt(TruckStation station, IReadOnlyCollection<Vehicle> vehicles)
    {
        List<ItemId> fuels = [.. Refuelling.VehiclesRefuellingAt(station, vehicles).Select(vehicle => vehicle.Fuel).OfType<ItemId>().Distinct()];
        return fuels.Count == 1 ? fuels[0] : null;
    }
}
