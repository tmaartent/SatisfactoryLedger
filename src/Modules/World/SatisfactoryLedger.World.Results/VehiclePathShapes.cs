using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.VehiclePaths;

using Wire = SatisfactoryLedger.World.Contracts.VehiclePaths;

namespace SatisfactoryLedger.World.Results;

public sealed record VehiclePathShapes(
    IReadOnlyList<VehiclePathShape> Paths,
    IReadOnlyList<TruckStationShape> TruckStations,
    IReadOnlyList<VehicleShape> Vehicles,
    bool HoldsSavedPlaces)
{
    private const int DecimalsOfACentimetre = 2;

    private const int DecimalsOfARate = 4;

    public static VehiclePathShapes Of(Wire.VehiclePathLayoutDocument? document, IReadOnlyDictionary<BuildableId, StationInTheFlow> inTheFlow) =>
        document is null
            ? new VehiclePathShapes([], [], [], false)
            : Of(DocumentToVehiclePathLayout.LayoutOf(document), inTheFlow, document.HoldsSavedPlaces ?? false);

    private static VehiclePathShapes Of(VehiclePathLayout layout, IReadOnlyDictionary<BuildableId, StationInTheFlow> inTheFlow, bool holdsSavedPlaces)
    {
        List<(VehiclePathNetwork Network, int Number, bool Unused)> networks =
            [.. layout.Networks.Select((network, number) => (network, number, layout.IsUnused(network)))];
        Dictionary<BuildableId, (int Number, bool Unused)> networkOf = networks
            .SelectMany(entry => entry.Network.Paths.Select(path => path.Id).Concat(entry.Network.Stations.Select(station => station.Id))
                .Select(id => (Id: id, Network: (entry.Number, entry.Unused))))
            .ToDictionary(entry => entry.Id, entry => entry.Network);
        IReadOnlyDictionary<BuildableId, TruckStationRefuelling> refuelling = Refuelling.OfTruckStations(layout.Stations, layout.Vehicles);
        var cargo = new StationCargo(layout, inTheFlow, refuelling);
        return new VehiclePathShapes(
        [
            .. layout.Paths.Select(path => new VehiclePathShape(
                path.Id.Id,
                path.Type.As<Wire.VehiclePathType>(),
                networkOf[path.Id].Number,
                networkOf[path.Id].Unused,
                path.Legacy,
                layout.ConditionOf(path).As<Wire.VehiclePathCondition>(),
                [.. path.Verdicts.Select(verdict => new Wire.PathVerdictDocument(verdict.For.As<Wire.VehicleType>(), verdict.Verdict, Math.Round(verdict.VirtualLengthMetres, DecimalsOfACentimetre)))],
                [.. path.Curve.Select(RailShapes.Answered)])),
        ],
        [
            .. layout.Stations.Select(station => StationOf(
                station, networkOf[station.Id], refuelling[station.Id], cargo.Of(station), inTheFlow.GetValueOrDefault(station.Id), layout.Vehicles)),
        ],
        [
            .. layout.Vehicles.Where(vehicle => vehicle.SavedPlace is not null).Select(vehicle => new VehicleShape(
                vehicle.Id.Id,
                vehicle.Type.As<Wire.VehicleType>(),
                RailShapes.Answered(vehicle.SavedPlace!.Place),
                vehicle.SavedPlace.Yaw)),
        ],
        holdsSavedPlaces);
    }

    private static TruckStationShape StationOf(
        TruckStation station,
        (int Number, bool Unused) network,
        TruckStationRefuelling refuelling,
        IReadOnlySet<ItemId> cargo,
        StationInTheFlow? inTheFlow,
        IReadOnlyCollection<Vehicle> vehicles) => new(
            station.Id.Id,
            station.Name,
            RailShapes.Answered(station.Place),
            station.Unloads,
            station.Fluid,
            network.Number,
            network.Unused,
            refuelling.Burn switch
            {
                FuelBurn.Known => Wire.StationRefuelling.Known,
                FuelBurn.NoOneRefuels => Wire.StationRefuelling.NoVehicleRefuels,
                _ => Wire.StationRefuelling.NotKnown,
            },
            refuelling.Burn is FuelBurn.Known known ? Math.Round(known.PerMinute.ToDouble(), DecimalsOfARate) : null,
            refuelling.OnlyKnownFuel?.Id,
            [.. cargo.Select(item => item.Id).Order(StringComparer.Ordinal)],
            inTheFlow?.InSlot?.Select(item => item.Id).ToList(),
            inTheFlow?.Stock?.ToDictionary(entry => entry.Key.Id, entry => entry.Value, StringComparer.Ordinal),
            [.. vehicles.Where(vehicle => vehicle.StopsAt(station)).Select(vehicle => new Wire.StoppingVehicle(vehicle.Name, vehicle.Type.As<Wire.VehicleType>()))]);
}
