using SatisfactoryLedger.World.Domain.VehiclePaths;

namespace SatisfactoryLedger.World.Domain.Tests.VehiclePaths;

internal sealed class VehiclePathLayoutBuilder
{
    private readonly List<VehiclePath> paths = [];

    private readonly List<Vehicle> vehicles = [];

    public static BuildableId Id(string name) => BuildableId.Of(name);

    public VehiclePathLayoutBuilder Path(string id, string from, string to, bool legacy = false)
    {
        paths.Add(new VehiclePath(Id(id), VehiclePathType.Universal, Id(from), Id(to), [], [], legacy, []));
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

    public VehiclePathLayoutBuilder Vehicle(string name, params string[] stops) =>
        Vehicle(name, VehicleType.Truck, stops);

    public VehiclePathLayoutBuilder Vehicle(string name, VehicleType type, params string[] stops)
    {
        vehicles.Add(new Vehicle(Id(name), type, name, [.. stops.Select(Id)]));
        return this;
    }

    public VehiclePathLayout Build() => new(paths, vehicles);
}
