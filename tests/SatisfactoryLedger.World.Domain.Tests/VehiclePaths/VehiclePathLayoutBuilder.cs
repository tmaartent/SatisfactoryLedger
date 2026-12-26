using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.Domain.Risks;
using SatisfactoryLedger.World.Domain.VehiclePaths;

namespace SatisfactoryLedger.World.Domain.Tests.VehiclePaths;

internal sealed class VehiclePathLayoutBuilder
{
    private readonly List<VehiclePath> paths = [];

    private readonly List<TruckStation> stations = [];

    private readonly List<Vehicle> vehicles = [];

    private readonly Dictionary<BuildableId, PointInMetres> placeOf = [];

    private readonly Dictionary<ItemId, decimal> fuelMegajoules = [];

    public static BuildableId Id(string name) => BuildableId.Of(name);

    public static IEnumerable<RiskKindCount<VehicleRiskKind>> KindsTheLayoutTells(RiskReport<VehicleRiskKind, VehicleRisk> report) =>
        report.Kinds.Where(kind => kind.Kind != VehicleRiskKind.FuelStopCantKeepUp);

    public VehiclePathLayoutBuilder Path(string id, string from, string to, bool legacy = false)
    {
        paths.Add(new VehiclePath(Id(id), VehiclePathType.Universal, Id(from), Id(to), [], [], legacy, [], BlockCount: 1));
        return this;
    }

    public VehiclePathLayoutBuilder Path(string id, string from, string to, double virtualMetres, VehiclePathType type = VehiclePathType.Universal)
    {
        PathVerdict[] verdicts =
        [
            .. Enum.GetValues<VehicleType>().Where(vehicle => vehicle != VehicleType.FluidTruck).Select(vehicle => new PathVerdict(vehicle, "Valid", virtualMetres)),
        ];
        paths.Add(new VehiclePath(Id(id), type, Id(from), Id(to), verdicts, [], false, [], BlockCount: 1));
        return this;
    }

    public VehiclePathLayoutBuilder Line(params string[] nodes)
    {
        for (int i = 0; i + 1 < nodes.Length; i++)
        {
            Path($"{nodes[i]}→{nodes[i + 1]}", nodes[i], nodes[i + 1]);
        }

        return this;
    }

    public VehiclePathLayoutBuilder Overlap(string path, int block, string other, int otherBlock)
    {
        int index = paths.FindIndex(candidate => candidate.Id == Id(path));
        paths[index] = paths[index] with { Overlaps = [.. paths[index].Overlaps, new BlockOverlap(block, new PathBlock(Id(other), otherBlock))] };
        return this;
    }

    public VehiclePathLayoutBuilder Blocks(string path, int? count)
    {
        int index = paths.FindIndex(candidate => candidate.Id == Id(path));
        paths[index] = paths[index] with { BlockCount = count };
        return this;
    }

    public VehiclePathLayoutBuilder Judge(string path, VehicleType vehicle, string verdict)
    {
        int index = paths.FindIndex(candidate => candidate.Id == Id(path));
        paths[index] = paths[index] with { Verdicts = [.. paths[index].Verdicts.Select(known => known.For == vehicle ? known with { Verdict = verdict } : known)] };
        return this;
    }

    public VehiclePathLayoutBuilder Node(string id, double x, double y, double z = 0)
    {
        placeOf[Id(id)] = new PointInMetres(x, y, z);
        return this;
    }

    public VehiclePathLayoutBuilder Station(string id, string dockingNode, double x = 0, double y = 0, bool fluid = false, bool? canRefuel = true, double z = 0)
    {
        stations.Add(new TruckStation(Id(id), id, Id(dockingNode), Unloads: false, Fluid: fluid, new PointInMetres(x, y, z)) { CanRefuel = canRefuel });
        return this;
    }

    public VehiclePathLayoutBuilder Record(string station, string vehicle, decimal secondsBetweenDocks)
    {
        int index = stations.FindIndex(candidate => candidate.Id == Id(station));
        stations[index] = stations[index] with { Records = [.. stations[index].Records, new StationRecord(Id(vehicle), 0, secondsBetweenDocks, false)] };
        return this;
    }

    public VehiclePathLayoutBuilder Vehicle(string name, params string[] stops) =>
        Vehicle(name, VehicleType.Truck, stops);

    public VehiclePathLayoutBuilder Vehicle(string name, VehicleType type, params string[] stops)
    {
        vehicles.Add(new Vehicle(Id(name), type, name, [.. stops.Select(Id)]));
        return this;
    }

    public VehiclePathLayoutBuilder Fuelled(string vehicle, string fuel)
    {
        int index = vehicles.FindIndex(candidate => candidate.Id == Id(vehicle));
        vehicles[index] = vehicles[index] with { Fuel = ItemId.Of(fuel) };
        return this;
    }

    public VehiclePathLayoutBuilder InSlot(string station, string fuel)
    {
        int index = stations.FindIndex(candidate => candidate.Id == Id(station));
        stations[index] = stations[index] with { Fuel = new StationFuel([ItemId.Of(fuel)], Belt: null) };
        return this;
    }

    public VehiclePathLayoutBuilder Energy(string fuel, decimal megajoules)
    {
        fuelMegajoules[ItemId.Of(fuel)] = megajoules;
        return this;
    }

    public VehiclePathLayout Build() =>
        new([.. paths.Select(path => path with { Curve = CurveOf(path) })], stations, vehicles) { FuelMegajoules = fuelMegajoules };

    private CurvePoint[] CurveOf(VehiclePath path)
    {
        if (!placeOf.TryGetValue(path.Start, out PointInMetres? start) || !placeOf.TryGetValue(path.End, out PointInMetres? end))
        {
            return [];
        }

        PointInMetres along = new(end.X - start.X, end.Y - start.Y, 0);
        return [new CurvePoint(start, along, along), new CurvePoint(end, along, along)];
    }
}
