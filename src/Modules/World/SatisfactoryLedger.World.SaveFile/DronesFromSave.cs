using SatisfactoryLedger.World.Domain;

using SatisfactorySaveNet.Abstracts.Extra;
using SatisfactorySaveNet.Abstracts.Model;
using SatisfactorySaveNet.Abstracts.Model.Properties;

using static SatisfactoryLedger.World.SaveFile.SavedProperties;

namespace SatisfactoryLedger.World.SaveFile;

internal static class DronesFromSave
{
    private const int DecimalsOfASecond = 2;

    public static SavedDrones Of(Dictionary<string, ComponentObject> byPath)
    {
        List<SavedDronePort> ports = PortsOf(byPath);
        return new SavedDrones(ports, DronesOf(byPath, [.. ports.Select(port => port.Id)]));
    }

    private static List<SavedDronePort> PortsOf(Dictionary<string, ComponentObject> byPath) =>
    [
        .. byPath.Values.OfType<ActorObject>()
            .Where(actor => GameClasses.IsDronePort(ShortName(actor.TypePath)))
            .Select(actor => PortOf(actor, byPath))
            .OrderBy(port => port.Id.Id, StringComparer.Ordinal),
    ];

    private static SavedDronePort PortOf(ActorObject port, Dictionary<string, ComponentObject> byPath)
    {
        string path = port.ObjectReference.PathName;
        string className = ShortName(port.TypePath);
        ComponentObject? info = Linked(port, "mInfo", byPath);
        return new SavedDronePort(BuildableId.Of(path), className, info is null ? "" : TextIn(info, "mBuildingTag"), PlaceOf(port), SaveFileReader.YawOf(port.Rotation))
        {
            HasPowerLine = HasPowerLine(port, byPath),
            FuelInSlot = [.. ItemsIn(byPath.GetValueOrDefault($"{path}.{GameClasses.FuelInventoryOf(className)}")).Keys.Order(StringComparer.Ordinal)],
            FuelBelt = JoinedTo($"{path}.{GameClasses.FuelPortOf(fluidTruckStation: false)}", byPath),
            CargoBelt = JoinedTo($"{path}.{GameClasses.DronePortCargoInput}", byPath),
            ToSend = ItemsIn(byPath.GetValueOrDefault($"{path}.{GameClasses.LoadingInventoryOf(className)}")),
            Route = info is null ? null : RouteOf(port, info, byPath),
        };
    }

    private static SavedDroneRoute? RouteOf(ActorObject port, ComponentObject info, Dictionary<string, ComponentObject> byPath)
    {
        ActorObject? paired = Linked(info, "mPairedStation", byPath) is { } pairedInfo ? Linked(pairedInfo, "mStation", byPath) as ActorObject : null;
        return DroneRoutes.Of(
            PositionOf(port),
            paired is null ? null : (BuildableId.Of(paired.ObjectReference.PathName), PositionOf(paired)),
            [
                .. StructsIn(info.Properties, "mLatestDroneTrips")
                    .Select(trip => trip.Values.OfType<FloatProperty>().FirstOrDefault(property => property.Name == "TripDuration")?.Value)
                    .OfType<float>(),
            ]);
    }

    private static List<SavedDrone> DronesOf(Dictionary<string, ComponentObject> byPath, HashSet<BuildableId> ports) =>
    [
        .. byPath.Values
            .Where(saved => GameClasses.IsDrone(ShortName(saved.TypePath)) && LinkedPath(saved, "mHomeStation") is not null)
            .Select(drone => new SavedDrone(BuildableId.Of(drone.ObjectReference.PathName), BuildableId.Of(LinkedPath(drone, "mHomeStation")!))
            {
                Fuel = NameIn(drone.Properties, "mActiveFuelName"),
                EnergyLeftMegajoules = EnergyLeftIn(drone),
                Queueing = QueueingOf(drone) is { } queueing && ports.Contains(queueing.Port) ? queueing : null,
            })
            .Where(drone => ports.Contains(drone.Home))
            .OrderBy(drone => drone.Id.Id, StringComparer.Ordinal),
    ];

    private static Dictionary<string, decimal> EnergyLeftIn(ComponentObject drone) =>
        StructsIn(drone.Properties, "mFuelData")
            .Select(energy => (Fuel: NameIn(energy.Values, "FuelTypeName"), Left: FloatIn(energy.Values, "EnergyLevel")))
            .Where(energy => energy.Fuel is not null && energy.Left > 0)
            .ToDictionary(energy => energy.Fuel!, energy => energy.Left, StringComparer.Ordinal);

    private static SavedQueueing? QueueingOf(ComponentObject drone) =>
        ((drone.ExtraData as DroneStationData)?.ActiveActions ?? [])
            .Where(action => action.Name == "DroneAction_RequestDocking" && EnumIn(action.Properties, "mCurrentState") != "SDescendToDockingLocation")
            .Select(action => (
                Port: action.Properties.OfType<ObjectProperty>().FirstOrDefault(property => property.Name == "mStation")?.Value.PathName,
                Seconds: FloatIn(action.Properties, "mTotalQueueTime")))
            .Where(request => !string.IsNullOrEmpty(request.Port))
            .Select(request => new SavedQueueing(BuildableId.Of(request.Port!), Math.Round(request.Seconds, DecimalsOfASecond)))
            .FirstOrDefault();

    private static string? NameIn(IEnumerable<Property> properties, string name) =>
        properties.OfType<NameProperty>().FirstOrDefault(property => property.Name == name)?.Value is { Length: > 0 } value && value != "None" ? value : null;

    private static decimal FloatIn(IEnumerable<Property> properties, string name) =>
        (decimal)(properties.OfType<FloatProperty>().FirstOrDefault(property => property.Name == name)?.Value ?? 0);

    private static ComponentObject? Linked(ComponentObject saved, string name, Dictionary<string, ComponentObject> byPath) =>
        LinkedPath(saved, name) is { } path ? byPath.GetValueOrDefault(path) : null;

    private static SavedPosition PositionOf(ActorObject actor) => new(actor.Position.X, actor.Position.Y, actor.Position.Z);
}
