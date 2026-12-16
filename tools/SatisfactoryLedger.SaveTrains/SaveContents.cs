using SatisfactorySaveNet;
using SatisfactorySaveNet.Abstracts.Extra;
using SatisfactorySaveNet.Abstracts.Model;
using SatisfactorySaveNet.Abstracts.Model.Properties;
using SatisfactorySaveNet.Abstracts.Model.Typed;

namespace SatisfactoryLedger.SaveTrains;

internal sealed class SaveContents
{
    private static readonly string[] VehicleTypes = ["BP_Locomotive_C", "BP_FreightWagon_C"];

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

    public IReadOnlyList<Sign> Signs() =>
    [
        .. objects.OfType<ActorObject>()
            .Select(actor => new Sign(FirstLineOn(actor), Place.OfActorAt(actor.Position.X, actor.Position.Y, actor.Position.Z)))
            .Where(sign => sign.Text.Length > 0),
    ];

    public IReadOnlyList<SavedTrain> Trains() =>
    [
        .. objects.Where(saved => TypeOf(saved) == "BP_Train_C")
            .Select(train => new SavedTrain(
                train.Properties.OfType<TextProperty>().FirstOrDefault(property => property.Name == "mTrainName")?.Value ?? "",
                [.. VehiclesOf(train).Select(PlaceOf)])),
    ];

    public IReadOnlyList<Place> VehiclesInNoTrain()
    {
        var inATrain = objects.Where(saved => TypeOf(saved) == "BP_Train_C").SelectMany(VehiclesOf).ToHashSet();
        return
        [
            .. objects.OfType<ActorObject>()
                .Where(actor => VehicleTypes.Contains(TypeOf(actor)) && !inATrain.Contains(actor.ObjectReference.PathName))
                .Select(actor => PlaceOf(actor.ObjectReference.PathName)),
        ];
    }

    private static string TypeOf(ComponentObject saved) => saved.TypePath[(saved.TypePath.LastIndexOf('.') + 1)..];

    private static string FirstLineOn(ActorObject actor)
    {
        if (actor.Properties.OfType<ArrayProperty>().FirstOrDefault(property => property.Name == "mPrefabTextElementSaveData")?.Property
            is not ArrayStructProperty elements)
        {
            return "";
        }

        var first = elements.Values.OfType<ArrayProperties>()
            .Select(element => element.Values.OfType<StrProperty>().FirstOrDefault(property => property.Name == "Text")?.Value)
            .FirstOrDefault(text => !string.IsNullOrWhiteSpace(text));
        return first?.ReplaceLineEndings(" ").Trim() ?? "";
    }

    private List<string> VehiclesOf(ComponentObject train)
    {
        var vehicles = new List<string>();
        var next = train.Properties.OfType<ObjectProperty>().FirstOrDefault(property => property.Name == "FirstVehicle")?.Value.PathName;
        while (!string.IsNullOrEmpty(next) && !vehicles.Contains(next) && byPath.GetValueOrDefault(next) is ActorObject vehicle)
        {
            vehicles.Add(next);
            next = vehicle.ExtraData is LocomotiveData coupled
                ? new[] { coupled.Previous.PathName, coupled.Next.PathName }.FirstOrDefault(path => !string.IsNullOrEmpty(path) && !vehicles.Contains(path))
                : null;
        }

        return vehicles;
    }

    private Place PlaceOf(string path)
    {
        var vehicle = (ActorObject)byPath[path];
        return Place.OfActorAt(vehicle.Position.X, vehicle.Position.Y, vehicle.Position.Z);
    }
}
