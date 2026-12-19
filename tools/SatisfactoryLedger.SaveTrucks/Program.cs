using SatisfactoryLedger.SaveTrucks;
using SatisfactorySaveNet.Abstracts.Model;
using SatisfactorySaveNet.Abstracts.Model.Properties;

var all = args.Contains("--all");
var paths = args.Contains("--paths");
var files = args.Where(arg => arg is not "--all" and not "--paths").ToList();
if (files.Count != 1 || !File.Exists(files[0]))
{
    Console.Error.WriteLine("""
        Prints what a save holds of truck stations and vehicles, to check a test world against the game: each station's
        name, fuel slot and per-vehicle records (mVehicleTracking: average fuel per dock, average time between docks), and
        each vehicle's identifier (name, stops, autopilot, error) with its fuel.

          SatisfactoryLedger.SaveTrucks <save file> [--all] [--paths]

        --all prints every saved property of the stations and vehicles, not only the ones named above.
        --paths also prints every vehicle path piece with all it saves: its spline, its nodes, and the game's verdict per
        vehicle type (mValidationData).
        The game leaves a property at its default value out of the save, so a property that isn't printed has its
        default (no error, not docked, load mode on), not an unknown value.
        It only reads the save: SatisfactorySaveNet can't write one.
        """);
    return 1;
}

var save = SaveContents.Read(files[0]);
string[] stationProperties = ["mVehicleTracking", "mForceVehicleFuelType", "mIsInLoadMode", "mDockedActor"];
string[] vehicleProperties = ["mCurrentFuelAmount", "mCurrentlyDockingStation", "mCurrentVehiclePathSegment"];

foreach (var station in save.Stations())
{
    Console.WriteLine($"Station {save.NameOf(station)} ({SaveContents.TypeOf(station)})");
    Console.WriteLine($"  fuel slot: {save.FuelIn(station)}");
    Print(save.IdentifierOf(station), all ? null : ["mDockingStationStatus"]);
    Print(station, all ? null : stationProperties);
    var dockingNode = save.Find(SaveContents.ObjectPath(station, "mDockingPathNode"));
    Console.WriteLine($"  docking node: {dockingNode?.ObjectReference.PathName ?? "(none)"}");
    Print(dockingNode, null);
    if (dockingNode is not null && !dockingNode.Properties.Any(property => property.Name is "mArrivingConnections" or "mLeavingConnections"))
    {
        Console.WriteLine($"  no path joins its docking node; nearest other path node: {save.NearestOtherNode(dockingNode)}");
    }
}

foreach (var identifier in save.VehicleIdentifiers())
{
    var vehicle = save.Find(SaveContents.ObjectPath(identifier, "mOwnerVehicle"));
    Console.WriteLine($"Vehicle {(vehicle is null ? "(none)" : SaveContents.TypeOf(vehicle))}");
    Print(identifier, null);
    if (identifier.Properties.OfType<ArrayProperty>().FirstOrDefault(property => property.Name == "mVehicleRoute") is { } route)
    {
        Console.WriteLine($"  stops: {string.Join(" → ", SavedValue.ItemsOf(route).Select(stop => save.StationNameAtNode(SavedValue.Of(stop))))}");
    }

    if (vehicle is not null)
    {
        Console.WriteLine($"  fuel tank: {save.FuelIn(vehicle)}");
        Print(vehicle, all ? null : vehicleProperties);
    }
}

if (paths)
{
    foreach (var path in save.Paths())
    {
        Console.WriteLine($"Path {path.ObjectReference.PathName}");
        Print(path, null);
    }
}

return 0;

static void Print(ComponentObject? saved, string[]? only)
{
    foreach (var property in saved?.Properties.Where(property => only is null || only.Contains(property.Name)) ?? [])
    {
        Console.WriteLine($"  {property.Name} = {SavedValue.Of(property)}");
    }
}
