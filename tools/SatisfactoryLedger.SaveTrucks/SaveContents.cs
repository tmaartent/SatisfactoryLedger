using System.Globalization;
using SatisfactorySaveNet;
using SatisfactorySaveNet.Abstracts.Model;
using SatisfactorySaveNet.Abstracts.Model.Properties;
using SatisfactorySaveNet.Abstracts.Model.Typed;

namespace SatisfactoryLedger.SaveTrucks;

internal sealed class SaveContents
{
    private static readonly string[] StationTypes = ["Build_TruckStation_C", "Build_FluidTruckStation_C"];

    private readonly List<ComponentObject> objects;
    private readonly Dictionary<string, ComponentObject> byPath;

    private SaveContents(List<ComponentObject> objects)
    {
        this.objects = objects;
        byPath = objects.DistinctBy(saved => saved.ObjectReference.PathName).ToDictionary(saved => saved.ObjectReference.PathName);
    }

    public static SaveContents Read(string path)
    {
        using var file = File.OpenRead(path);
        if (SaveFileSerializer.Instance.Deserialize(file).Body is not BodyV8 body)
        {
            throw new InvalidDataException("The save's body isn't one this library reads (version 8).");
        }

        return new SaveContents([.. body.Levels.SelectMany(level => level.Objects)]);
    }

    public IEnumerable<ComponentObject> Stations() => objects.Where(saved => StationTypes.Contains(TypeOf(saved)));

    public IEnumerable<ComponentObject> Paths() => objects.Where(saved => TypeOf(saved).StartsWith("Build_VehiclePath_", StringComparison.Ordinal));

    public IEnumerable<ComponentObject> VehicleIdentifiers() => objects.Where(saved => TypeOf(saved) == "FGWheeledVehicleIdentifier");

    public ComponentObject? IdentifierOf(ComponentObject station) =>
        objects.FirstOrDefault(saved => TypeOf(saved) == "FGDockingStationIdentifier"
            && ObjectPath(saved, "mStation") == station.ObjectReference.PathName);

    public ComponentObject? Find(string? path) => path is null ? null : byPath.GetValueOrDefault(path);

    public string StationNameAtNode(string nodeGuid)
    {
        var node = objects.FirstOrDefault(saved => saved.Properties.OfType<StructProperty>()
            .Any(property => property.Name == "mPathNodeGUID" && SavedValue.Of(property) == nodeGuid)
            && TypeOf(saved) != "FGDockingStationIdentifier");
        var station = node is null ? null : Stations().FirstOrDefault(saved => ObjectPath(saved, "mDockingPathNode") == node.ObjectReference.PathName);
        return station is null ? $"node {nodeGuid}" : NameOf(station);
    }

    public string NameOf(ComponentObject station) => IdentifierOf(station)?.Properties.FirstOrDefault(property => property.Name == "mStationName") is { } name
        ? SavedValue.Of(name)
        : station.ObjectReference.PathName;

    public string FuelIn(ComponentObject owner)
    {
        var stacks = Find($"{owner.ObjectReference.PathName}.FuelInventory")?.Properties.OfType<ArrayProperty>().FirstOrDefault(property => property.Name == "mInventoryStacks")?.Property
            as ArrayStructProperty;
        var items = (stacks?.Values.OfType<ArrayProperties>() ?? [])
            .Select(stack => stack.Values.OfType<StructProperty>().FirstOrDefault(property => property.Name == "Item")?.Value)
            .OfType<InventoryItem>()
            .Where(item => item.ItemType.Length > 0 && item.ExtraProperty is IntProperty { Value: > 0 })
            .Select(item => $"{item.ItemType[(item.ItemType.LastIndexOf('.') + 1)..]} ×{((IntProperty)item.ExtraProperty!).Value}")
            .ToList();
        return items.Count > 0 ? string.Join(", ", items) : "empty";
    }

    public string NearestOtherNode(ComponentObject node)
    {
        if (node is not ActorObject here)
        {
            return "(no position)";
        }

        var nearest = objects.OfType<ActorObject>()
            .Where(other => TypeOf(other).StartsWith("Build_VehiclePathNode_", StringComparison.Ordinal) && other != here)
            .Select(other => (Node: other, Metres: Math.Sqrt(
                Math.Pow(other.Position.X - here.Position.X, 2) + Math.Pow(other.Position.Y - here.Position.Y, 2) + Math.Pow(other.Position.Z - here.Position.Z, 2)) / 100))
            .MinBy(found => found.Metres);
        return nearest.Node is null
            ? "(none)"
            : string.Create(CultureInfo.InvariantCulture, $"{nearest.Node.ObjectReference.PathName}, {nearest.Metres:F1} m away");
    }

    public static string TypeOf(ComponentObject saved) => saved.TypePath[(saved.TypePath.LastIndexOf('.') + 1)..];

    public static string? ObjectPath(ComponentObject saved, string property) =>
        saved.Properties.OfType<ObjectProperty>().FirstOrDefault(found => found.Name == property)?.Value.PathName;
}
