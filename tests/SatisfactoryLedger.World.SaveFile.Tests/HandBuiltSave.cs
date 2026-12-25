using SatisfactorySaveNet.Abstracts.Maths.Vector;
using SatisfactorySaveNet.Abstracts.Model;
using SatisfactorySaveNet.Abstracts.Model.Properties;
using SatisfactorySaveNet.Abstracts.Model.Typed;

namespace SatisfactoryLedger.World.SaveFile.Tests;

internal static class HandBuiltSave
{
    public const string LevelPath = "Persistent_Level:PersistentLevel.";

    public static Dictionary<string, ComponentObject> SavedObjects(IEnumerable<ComponentObject> objects) =>
        objects.ToDictionary(saved => saved.ObjectReference.PathName, StringComparer.Ordinal);

    public static ActorObject TrackActor(string path, double fromX = 0, double toX = 0) => new()
    {
        TypePath = "/Game/FactoryGame/Buildable/Factory/Train/Track/Build_RailroadTrack.Build_RailroadTrack_C",
        ObjectReference = Reference(path),
        Components = [Reference(path + ".TrackConnection0"), Reference(path + ".TrackConnection1")],
        Properties =
        [
            new ArrayProperty
            {
                Name = "mSplineData",
                Property = new ArrayStructProperty { Values = [SplinePoint(fromX), SplinePoint(toX)] },
            },
        ],
    };

    private static ArrayProperties SplinePoint(double x) => new()
    {
        Values = [new StructProperty { Name = "Location", Value = new VectorD { Value = new Vector3D(x, 0, 0) } }],
    };

    public static ComponentObject TrackConnection(string path, params string[] joined) => new()
    {
        TypePath = "/Script/FactoryGame.FGRailroadTrackConnectionComponent",
        ObjectReference = Reference(path),
        Properties = joined.Length == 0 ? [] : [References("mConnectedComponents", joined)],
    };

    public static ComponentObject Inventory(string path, string item, int count) => new()
    {
        TypePath = "/Script/FactoryGame.FGInventoryComponent",
        ObjectReference = Reference(path),
        Properties =
        [
            new ArrayProperty { Name = "mInventoryStacks", Property = new ArrayStructProperty { Values = [Stack(item, count)] } },
        ],
    };

    private static ArrayProperties Stack(string item, int count) => new()
    {
        Values =
        [
            new StructProperty
            {
                Name = "Item",
                Value = new InventoryItem { ItemType = $"/Game/FactoryGame/Resource/{item}.{item}", ItemState = null, ExtraProperty = new IntProperty { Name = "NumItems", Value = count } },
            },
        ],
    };

    public static ArrayProperty References(string name, params string[] paths) => new()
    {
        Name = name,
        Property = new ArrayObjectProperty { Values = [.. paths.Select(Reference)] },
    };

    public static ObjectProperty Link(string name, string path) => new() { Name = name, Value = Reference(path) };

    public static ObjectReference Reference(string path) => new() { LevelName = "Persistent_Level", PathName = path };

}
