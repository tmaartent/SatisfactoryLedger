using SatisfactoryLedger.World.Contracts.VehiclePaths;
using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.VehiclePaths;
using SatisfactoryLedger.World.Results;
using SatisfactoryLedger.World.SaveFile;
using SatisfactoryLedger.World.Snapshots;
using SatisfactoryLedger.World.Vehicles;

namespace SatisfactoryLedger.World.Tests;

internal static class TruckTestWorld
{
    private static readonly Lazy<SavedWorld> LazySaved = new(() =>
    {
        using FileStream file = File.OpenRead("Fixtures/TruckTestWorld.sav");
        return SaveFileReader.Read(file);
    });

    private static readonly Lazy<SnapshotDocument> LazyDocument =
        new(() => SnapshotDocument.FromJson(SnapshotDocument.Create(LazySaved.Value, TestWorldSnapshot.Catalog).ToJson()));

    private static readonly ThreadLocal<VehiclePathLayout> LayoutOfThisThread = new(() => DocumentToVehiclePathLayout.LayoutOf(VehiclePathsDocument.From(Document).Layout!));

    public static SnapshotDocument Document => LazyDocument.Value;

    public static VehiclePathLayout Layout => LayoutOfThisThread.Value!;

    public static BuildableId Path(string number) => BuildableId.Of($"Persistent_Level:PersistentLevel.Build_VehiclePath_Universal_C_{number}");

    public static Vehicle Vehicle(string name) => Assert.Single(Layout.Vehicles, vehicle => vehicle.Name == name);

    public static VehiclePathNetwork NetworkOf(Vehicle vehicle) =>
        Assert.Single(Layout.Networks, network => vehicle.Stops.Any(network.Nodes.Contains));
}
