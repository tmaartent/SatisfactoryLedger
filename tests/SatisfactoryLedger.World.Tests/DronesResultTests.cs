using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;

using SatisfactoryLedger.World.Contracts.Drones;
using SatisfactoryLedger.World.Contracts.Rails;
using SatisfactoryLedger.World.Drones;
using SatisfactoryLedger.World.Results;
using SatisfactoryLedger.World.Snapshots;

using DronePortDocument = SatisfactoryLedger.World.Contracts.Drones.DronePortDocument;
using PositionDocument = SatisfactoryLedger.World.Contracts.Rails.PositionDocument;

namespace SatisfactoryLedger.World.Tests;

public class DronesResultTests
{
    private const string HandBuiltDronesFixture = "Fixtures/HandBuiltDrones.json";

    private static DronePortDocument Port(string id, string name, PositionDocument place, string? pairedWith = null) =>
        new(id, TestDrones.PortClass, name, place, 0, true, [], null, null, new Dictionary<string, decimal>(), pairedWith is null ? null : new DroneRouteDocument(pairedWith, 1_000, null));

    private static DroneDocument Drone(string id, string home, QueueingDocument? queueing = null) =>
        new(id, home, null, new Dictionary<string, decimal>(), queueing);

    private static readonly DroneLayoutDocument HandBuilt = new(
        [
            Port("iron", "Iron Hub", new PositionDocument(10_000, 20_000, 300)),
            Port("copper", "Copper Outpost", new PositionDocument(-50_000, 1_234.567, 0), pairedWith: "iron"),
            Port("nameless", "", new PositionDocument(0, 90_000, 0), pairedWith: "iron"),
            Port("spare", "Spare", new PositionDocument(0, 0, 0), pairedWith: "copper"),
        ],
        [
            Drone("nameless's drone", "nameless"),
            Drone("iron's drone", "iron"),
            Drone("copper's drone", "copper", new QueueingDocument("iron", 594.96m)),
        ]);

    private static DronesResult Compute(DroneLayoutDocument? layout) => DronesResult.Compute(new DronesDocument(DronesDocument.CurrentVersion, layout));

    [Fact]
    public void A_drone_is_answered_with_the_names_and_places_of_the_two_ports_it_flies_between()
    {
        DroneResult drone = Compute(HandBuilt).Drones[0];

        Assert.Equal("copper's drone", drone.Id);
        Assert.Equal(new DronePortResult("copper", "Copper Outpost", new PointResult(-500, 12.35, 0)), drone.Home);
        Assert.Equal(new DronePortResult("iron", "Iron Hub", new PointResult(100, 200, 3)), drone.PairedWith);
    }

    [Fact]
    public void A_drone_whose_port_has_no_pairing_is_answered_without_a_port_it_flies_to()
    {
        Assert.Null(Assert.Single(Compute(HandBuilt).Drones, drone => drone.Id == "iron's drone").PairedWith);
    }

    [Fact]
    public void A_drone_that_was_queueing_says_at_which_port_and_how_long()
    {
        QueueingResult? queueing = Compute(HandBuilt).Drones[0].Queueing;

        Assert.Equal(("Iron Hub", 594.96m), (queueing?.Port.Name, queueing?.Seconds));
    }

    [Fact]
    public void Every_port_is_answered_one_without_a_drone_too()
    {
        Assert.Equal(["iron", "copper", "nameless", "spare"], Compute(HandBuilt).Ports.Select(port => port.Id));
    }

    [Fact]
    public void A_snapshot_from_before_drones_were_read_says_it_holds_none()
    {
        var snapshot = SnapshotDocument.FromJson(File.ReadAllText("Fixtures/RailTestWorldSnapshotV17.json"));

        DronesResult result = DronesResult.Compute(DronesDocument.From(snapshot));

        Assert.False(result.HoldsDrones);
        Assert.Empty(result.Drones);
        Assert.True(Compute(new DroneLayoutDocument([], [])).HoldsDrones);
    }

    [Fact]
    public void The_hand_built_worlds_stored_drones_are_what_the_job_works_out()
    {
        string computed = Compute(HandBuilt).ToJson();
        if (Environment.GetEnvironmentVariable("REGENERATE_DRONE_FIXTURES") == "1")
        {
            File.WriteAllText(
                Path.Combine(Source(), HandBuiltDronesFixture),
                JsonNode.Parse(computed)!.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + Environment.NewLine);
            return;
        }

        Assert.True(
            File.Exists(HandBuiltDronesFixture) && DronesResult.FromJson(File.ReadAllText(HandBuiltDronesFixture)).ToJson() == computed,
            $"{HandBuiltDronesFixture} is not what the job works out now: a change to stored drones raises DronesResult.CurrentVersion; "
                + "then run this test with REGENERATE_DRONE_FIXTURES=1, and look at the diff");
    }

    [Fact]
    public void The_stored_drones_fixture_is_of_the_current_version()
    {
        Assert.Equal(DronesResult.CurrentVersion, DronesResult.FromJson(File.ReadAllText(HandBuiltDronesFixture)).Version);
    }

    private static string Source([CallerFilePath] string file = "") => Path.GetDirectoryName(file)!;
}
