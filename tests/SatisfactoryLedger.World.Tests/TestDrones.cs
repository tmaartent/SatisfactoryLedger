using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.SaveFile;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Tests;

internal static class TestDrones
{
    public const string PortClass = "Build_DroneStation_C";

    public static SavedDronePort Port(BuildableId id) => new(id, PortClass, id.Id, new PointInMetres(0, 0, 0), 0);

    public static SavedDrones EachWithADrone(params SavedDronePort[] ports) =>
        new(ports, [.. ports.Select(port => new SavedDrone(BuildableId.Of($"{port.Id.Id}.Drone"), port.Id))]);

    public static SnapshotDocument AsBeforeDronesWereRead(SnapshotDocument snapshot) => SnapshotDocument.FromJson((snapshot with
    {
        Version = 21,
        Drones = null,
        Buildables =
        [
            .. snapshot.Buildables.Select(buildable => buildable with
            {
                Drone = snapshot.Drones!.Ports.SingleOrDefault(port => port.Id == buildable.Id)?.Route,
            }),
        ],
    }).ToJson());
}
