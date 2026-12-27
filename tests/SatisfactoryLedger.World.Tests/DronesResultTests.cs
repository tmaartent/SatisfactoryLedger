using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;

using SatisfactoryLedger.World.Contracts.Drones;
using SatisfactoryLedger.World.Contracts.Risks;
using SatisfactoryLedger.World.Contracts.Rails;
using SatisfactoryLedger.World.Drones;
using SatisfactoryLedger.World.Results;
using SatisfactoryLedger.World.Snapshots;

using DronePortDocument = SatisfactoryLedger.World.Contracts.Drones.DronePortDocument;
using PositionDocument = SatisfactoryLedger.World.Contracts.Rails.PositionDocument;

namespace SatisfactoryLedger.World.Tests;

public class DronesResultTests
{
    private const string Battery = "Desc_Battery_C";
    private const string HandBuiltDronesFixture = "Fixtures/HandBuiltDrones.json";

    private static DronePortDocument Port(string id, string name, PositionDocument place, string? pairedWith = null, bool power = true, bool fuel = false, bool cargo = false) =>
        new(id, TestDrones.PortClass, name, place, 0, power, [], null, null, new Dictionary<string, decimal>(), pairedWith is null ? null : new DroneRouteDocument(pairedWith, 1_000, null), fuel, cargo);

    private static DroneDocument Drone(string id, string home, QueueingDocument? queueing = null, string? fuel = null) =>
        new(id, home, fuel, new Dictionary<string, decimal>(), queueing);

    private static readonly DroneLayoutDocument HandBuilt = new(
        [
            Port("iron", "Iron Hub", new PositionDocument(10_000, 20_000, 300), power: false),
            Port("copper", "Copper Outpost", new PositionDocument(-50_000, 1_234.567, 0), pairedWith: "iron", fuel: true),
            Port("nameless", "", new PositionDocument(0, 90_000, 0), pairedWith: "iron", cargo: true),
            Port("spare", "Spare", new PositionDocument(0, 0, 0), pairedWith: "copper"),
            Port("steel", "Steel Yard", new PositionDocument(100_000, 0, 0), pairedWith: "iron", fuel: true, cargo: true),
            Port("zinc", "Zinc Works", new PositionDocument(0, 200_000, 0), pairedWith: "iron", fuel: true, cargo: true),
        ],
        [
            Drone("nameless's drone", "nameless"),
            Drone("iron's drone", "iron"),
            Drone("copper's drone", "copper", new QueueingDocument("iron", 594.96m), Battery),
            Drone("steel's drone", "steel", fuel: Battery),
            Drone("zinc's drone", "zinc", fuel: Battery),
        ],
        new Dictionary<string, decimal> { [Battery] = 75 });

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
        Assert.Equal(["copper", "iron", "spare", "steel", "zinc", "nameless"], Compute(HandBuilt).Ports.Select(entry => entry.Port.Id));
    }

    [Fact]
    public void A_port_says_which_port_it_is_paired_with_and_how_far_that_is_without_a_drone_too()
    {
        PortRisksResult[] ports = [.. Compute(HandBuilt).Ports.Where(entry => entry.Port.Id is "iron" or "spare")];

        Assert.Equal([(null, null), ("Copper Outpost", 1_000m)], ports.Select(entry => (entry.PairedWith?.Name, entry.FlatDistanceMetres)));
    }

    [Fact]
    public void Each_port_of_a_pairing_says_its_own_which_the_other_need_not_return()
    {
        DronesResult result = Compute(new DroneLayoutDocument(
            [
                Port("a", "A", new PositionDocument(0, 0, 0), pairedWith: "b"),
                Port("b", "B", new PositionDocument(100_000, 0, 0), pairedWith: "a"),
                Port("c", "C", new PositionDocument(0, 100_000, 0), pairedWith: "a"),
            ],
            []));

        Assert.Equal([("A", "B"), ("B", "A"), ("C", "A")], result.Ports.Select(entry => (entry.Port.Name, entry.PairedWith?.Name)));
    }

    [Fact]
    public void A_port_points_at_the_drones_based_there_those_flying_in_and_those_queueing_there()
    {
        DronesResult result = Compute(HandBuilt);
        string[] Named(IReadOnlyList<int> drones) => [.. drones.Select(drone => result.Drones[drone].Id)];

        PortRisksResult iron = Assert.Single(result.Ports, entry => entry.Port.Id == "iron");
        PortRisksResult copper = Assert.Single(result.Ports, entry => entry.Port.Id == "copper");

        Assert.Equal(["iron's drone"], Named(iron.BasedIndexes));
        Assert.Equal(["copper's drone", "steel's drone", "zinc's drone", "nameless's drone"], Named(iron.FlyingInIndexes));
        Assert.Equal(["copper's drone"], Named(iron.QueueingIndexes));
        Assert.Equal((1, 0, 0), (copper.BasedIndexes.Count, copper.FlyingInIndexes.Count, copper.QueueingIndexes.Count));
    }

    [Fact]
    public void A_port_says_whether_a_drone_can_refuel_there()
    {
        Assert.Equal(["copper", "steel", "zinc"], Compute(HandBuilt).Ports.Where(entry => entry.CanRefuel).Select(entry => entry.Port.Id));
    }

    [Fact]
    [Trait("Rule", "BR-A31")]
    public void A_drone_points_at_the_risks_it_shows_and_a_port_at_those_without_a_flight()
    {
        DronesResult result = Compute(HandBuilt);

        Assert.Equal(
            [
                (DroneRiskKind.PortWithoutPower, "iron"),
                (DroneRiskKind.DroneWithoutPairing, "iron"),
                (DroneRiskKind.PairingWithoutDrone, "spare"),
                (DroneRiskKind.NoFuelAtEitherPort, "nameless"),
                (DroneRiskKind.CrowdedPort, "iron"),
                (DroneRiskKind.NothingToCarry, "copper"),
            ],
            result.DroneRisks.Risks.Select(risk => (risk.Kind, risk.Port.Id)));
        Assert.Equal(
            [("copper's drone", "0,4,5"), ("iron's drone", ""), ("steel's drone", "0,4"), ("zinc's drone", "0,4"), ("nameless's drone", "0,3,4")],
            result.Drones.Select(drone => (drone.Id, string.Join(",", drone.RiskIndexes))));
        Assert.Equal(
            [("copper", ""), ("iron", "0,1"), ("spare", "2"), ("steel", ""), ("zinc", ""), ("nameless", "")],
            result.Ports.Select(entry => (entry.Port.Id, string.Join(",", entry.RiskIndexes))));
    }

    [Fact]
    [Trait("Rule", "BR-A31")]
    public void A_crowded_port_is_stored_with_its_figures_and_its_kind_with_the_ports_that_were_not_checked()
    {
        var report = Compute(HandBuilt).DroneRisks;

        Assert.Equal(
            [new DesignRiskNumberDocument("drones", 4, null), new DesignRiskNumberDocument("dock busy, at least", 118.9, "%")],
            report.Risks.Single(risk => risk.Kind == DroneRiskKind.CrowdedPort).Numbers);
        Assert.StartsWith(
            "Not checked at a port without a name:",
            report.Kinds.Single(kind => kind.Kind == DroneRiskKind.CrowdedPort).NotCheckedBecause,
            StringComparison.Ordinal);
    }

    [Theory]
    [Trait("Rule", "BR-A31")]
    [InlineData(Battery, null, null)]
    [InlineData(null, Battery, null)]
    [InlineData(null, null, Battery)]
    public void The_fuel_a_drone_burns_has_energy_from_or_finds_in_a_slot_gives_its_speed(string? burnt, string? left, string? inSlot)
    {
        DroneDocument drone = Drone("the drone", "home", fuel: burnt) with { EnergyLeftMegajoules = left is null ? new Dictionary<string, decimal>() : new Dictionary<string, decimal> { [left] = 1 } };
        DronePortDocument home = Port("home", "Home", new PositionDocument(0, 0, 0), pairedWith: "hub") with { FuelInSlot = inSlot is null ? [] : [inSlot] };
        var layout = new DroneLayoutDocument([home, Port("hub", "Hub", new PositionDocument(0, 0, 0))], [drone], new Dictionary<string, decimal> { [Battery] = 75 });

        Assert.All(Compute(layout).DroneRisks.Kinds, kind => Assert.Null(kind.NotCheckedBecause));
    }

    [Fact]
    [Trait("Rule", "BR-A31")]
    public void Energy_left_in_a_drone_doesnt_cancel_that_neither_port_has_fuel()
    {
        DroneDocument flying = Drone("the drone", "home") with { Fuel = "Desc_Battery_C", EnergyLeftMegajoules = new Dictionary<string, decimal> { ["Desc_Battery_C"] = 66_000 } };
        DronePortDocument[] ports = [Port("home", "Home", new PositionDocument(0, 0, 0), pairedWith: "hub", cargo: true), Port("hub", "Hub", new PositionDocument(0, 0, 0))];

        Assert.Equal(DroneRiskKind.NoFuelAtEitherPort, Assert.Single(Compute(new DroneLayoutDocument(ports, [flying])).DroneRisks.Risks).Kind);
    }

    [Fact]
    [Trait("Rule", "BR-A31")]
    public void The_drone_risks_of_a_snapshot_from_before_drones_were_read_are_not_checked_and_say_why()
    {
        Assert.Contains("import the save again", Compute(null).DroneRisks.NotCheckedBecause, StringComparison.Ordinal);
        Assert.Null(Compute(new DroneLayoutDocument([], [])).DroneRisks.NotCheckedBecause);
    }

    [Theory]
    [InlineData(typeof(Domain.Drones.DroneRiskKind), typeof(DroneRiskKind))]
    [InlineData(typeof(Domain.Drones.DroneRiskOrder), typeof(DroneRiskOrder))]
    public void Every_kind_and_order_of_the_drone_risks_is_in_the_stored_result_by_the_same_name(Type domain, Type wire)
    {
        Assert.Equal(Enum.GetNames(domain), Enum.GetNames(wire));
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
