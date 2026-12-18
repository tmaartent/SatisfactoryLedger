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

    /// <summary>A vehicle's identifier holds its name, stops, autopilot and error; its vehicle is mOwnerVehicle.</summary>
    public IEnumerable<ComponentObject> VehicleIdentifiers() => objects.Where(saved => TypeOf(saved) == "FGWheeledVehicleIdentifier");

    /// <summary>A station's name lives on a separate identifier that points back at it.</summary>
    public ComponentObject? IdentifierOf(ComponentObject station) =>
        objects.FirstOrDefault(saved => TypeOf(saved) == "FGDockingStationIdentifier"
            && ObjectPath(saved, "mStation") == station.ObjectReference.PathName);

    public ComponentObject? Find(string? path) => path is null ? null : byPath.GetValueOrDefault(path);

    /// <summary>The station whose docking node has this GUID: how a vehicle's stop names a station.</summary>
    public string StationAt(string nodeGuid)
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

    /// <summary>What lies in an inventory component (the actor's path plus ".FuelInventory", as stations name theirs).</summary>
    public string ItemsIn(string componentPath)
    {
        var stacks = Find(componentPath)?.Properties.OfType<ArrayProperty>().FirstOrDefault(property => property.Name == "mInventoryStacks")?.Property
            as ArrayStructProperty;
        var items = (stacks?.Values.OfType<ArrayProperties>() ?? [])
            .Select(stack => stack.Values.OfType<StructProperty>().FirstOrDefault(property => property.Name == "Item")?.Value)
            .OfType<InventoryItem>()
            .Where(item => item.ItemType.Length > 0 && item.ExtraProperty is IntProperty { Value: > 0 })
            .Select(item => $"{item.ItemType[(item.ItemType.LastIndexOf('.') + 1)..]} ×{((IntProperty)item.ExtraProperty!).Value}")
            .ToList();
        return items.Count > 0 ? string.Join(", ", items) : "empty";
    }

    public static string TypeOf(ComponentObject saved) => saved.TypePath[(saved.TypePath.LastIndexOf('.') + 1)..];

    public static string? ObjectPath(ComponentObject saved, string property) =>
        saved.Properties.OfType<ObjectProperty>().FirstOrDefault(found => found.Name == property)?.Value.PathName;
}
