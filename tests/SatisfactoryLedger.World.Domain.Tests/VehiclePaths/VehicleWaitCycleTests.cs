using SatisfactoryLedger.World.Domain.Pipes;
using SatisfactoryLedger.World.Domain.Risks;
using SatisfactoryLedger.World.Domain.VehiclePaths;

using static SatisfactoryLedger.World.Domain.Tests.VehiclePaths.VehiclePathLayoutBuilder;

namespace SatisfactoryLedger.World.Domain.Tests.VehiclePaths;

[Trait("Rule", "BR-A30")]
public class VehicleWaitCycleTests
{
    [Fact]
    public void Two_vehicles_at_stops_inside_intersections_that_each_need_the_others_are_a_wait_cycle()
    {
        VehicleRisk risk = Assert.Single(VehicleRisks.Find(BothDrive(Roads()).Build()).Risks);

        Assert.Equal((VehicleRiskKind.WaitCycleAtIntersections, Id("east stop")), (risk.Kind, risk.Stop));
        Assert.Equal([Id("east truck"), Id("west truck")], risk.Vehicles);
        Assert.Equal([Id("east stop"), Id("west stop")], risk.Waits.Select(wait => wait.Stop));
        Assert.Equal([[Id("east truck")], [Id("west truck")]], risk.Waits.Select(wait => wait.Vehicles));
        Assert.Equal([new DesignRiskNumber("stops", Count: 2), new DesignRiskNumber("vehicles", Count: 2)], risk.Numbers);
    }

    [Fact]
    public void Each_step_of_a_wait_cycle_names_every_vehicle_that_can_make_it()
    {
        VehicleRisk risk = Assert.Single(WaitCyclesIn(BothDrive(Roads()).Vehicle("second east truck", "east stop", "east far")));

        Assert.Equal([[Id("east truck"), Id("second east truck")], [Id("west truck")]], risk.Waits.Select(wait => wait.Vehicles));
    }

    [Fact]
    public void A_stop_with_two_ways_in_gives_one_wait_cycle_with_the_vehicles_of_both()
    {
        VehicleRisk risk = Assert.Single(WaitCyclesIn(BothDrive(Roads())
            .Path("other east in", "other east far", "east stop")
            .Path("other east out", "east stop", "other east far")
            .Blocks("other east out", 2)
            .Overlap("other east out", 0, "west in", 0)
            .Overlap("west out", 0, "other east in", 0)
            .Vehicle("other east truck", "east stop", "other east far")));

        Assert.Equal([Id("east stop"), Id("west stop")], risk.Waits.Select(wait => wait.Stop));
        Assert.Equal([[Id("east truck"), Id("other east truck")], [Id("west truck")]], risk.Waits.Select(wait => wait.Vehicles));
    }

    [Fact]
    public void One_vehicle_stopping_at_both_stops_cant_wait_for_itself()
    {
        Assert.Empty(WaitCyclesIn(Roads()
            .Path("over", "east far", "west far")
            .Path("back over", "west far", "east far")
            .Vehicle("only truck", "east stop", "east far", "west far", "west stop", "west far", "east far")));
    }

    [Fact]
    public void A_vehicle_whose_last_block_before_a_stop_is_free_holds_no_intersection_there()
    {
        Assert.Empty(WaitCyclesIn(BothDrive(Roads()).Blocks("west in", 2)));
    }

    [Fact]
    public void A_vehicle_that_leaves_a_stop_over_a_free_block_waits_for_nobody_there()
    {
        Assert.Empty(WaitCyclesIn(BothDrive(Roads(wantedBlock: 1))));
    }

    [Fact]
    public void A_vehicle_takes_the_intersection_blocks_up_to_the_first_free_one_at_once()
    {
        Assert.Single(WaitCyclesIn(BothDrive(Roads(wantedBlock: 1)
            .Path("aside", "aside start", "aside end")
            .Overlap("east out", 0, "aside", 0))));
    }

    [Fact]
    public void Two_stops_whose_blocks_overlap_cant_both_be_held_and_so_cant_lock()
    {
        Assert.Empty(WaitCyclesIn(BothDrive(Roads()).Overlap("east in", 0, "west in", 0)));
    }

    [Fact]
    public void An_unpredictable_leg_holds_no_intersection()
    {
        Assert.Empty(WaitCyclesIn(BothDrive(Roads()).Path("east in too", "east far", "east stop")));
    }

    [Fact]
    public void A_legacy_path_is_skipped_for_intersections_and_the_report_says_so()
    {
        RiskReport<VehicleRiskKind, VehicleRisk> report = VehicleRisks.Find(BothDrive(Roads(legacyWestIn: true)).Build());

        Assert.Empty(report.Risks);
        RiskKindCount<VehicleRiskKind> skipped = Assert.Single(KindsTheLayoutTells(report), kind => kind.NotCheckedBecause is not null);
        Assert.Equal(
            (VehicleRiskKind.WaitCycleAtIntersections, "1 legacy path on the vehicles' routes was skipped: the game doesn't work out its intersections."),
            (skipped.Kind, skipped.NotCheckedBecause));
    }

    [Fact]
    public void A_legacy_path_no_vehicle_drives_leaves_the_wait_cycles_checked()
    {
        RiskReport<VehicleRiskKind, VehicleRisk> report = VehicleRisks.Find(BothDrive(Roads()).Path("old", "old start", "old end", legacy: true).Build());

        Assert.All(KindsTheLayoutTells(report), kind => Assert.Null(kind.NotCheckedBecause));
    }

    [Fact]
    public void A_snapshot_that_doesnt_hold_its_paths_blocks_has_its_wait_cycles_not_checked()
    {
        RiskReport<VehicleRiskKind, VehicleRisk> report = VehicleRisks.Find(BothDrive(Roads()).Blocks("east in", null).Build());

        Assert.Empty(report.Risks);
        RiskKindCount<VehicleRiskKind> notChecked = Assert.Single(KindsTheLayoutTells(report), kind => kind.NotCheckedBecause is not null);
        Assert.Equal(
            (VehicleRiskKind.WaitCycleAtIntersections, "The snapshot doesn't hold the blocks of its vehicle paths: import the save again to check this."),
            (notChecked.Kind, notChecked.NotCheckedBecause));
    }

    private static IEnumerable<VehicleRisk> WaitCyclesIn(VehiclePathLayoutBuilder layout) =>
        VehicleRisks.Find(layout.Build()).Risks.Where(risk => risk.Kind == VehicleRiskKind.WaitCycleAtIntersections);

    private static VehiclePathLayoutBuilder BothDrive(VehiclePathLayoutBuilder roads) =>
        roads.Vehicle("east truck", "east stop", "east far").Vehicle("west truck", "west stop", "west far");

    private static VehiclePathLayoutBuilder Roads(int wantedBlock = 0, bool legacyWestIn = false) =>
        new VehiclePathLayoutBuilder()
            .Path("east in", "east far", "east stop")
            .Path("east out", "east stop", "east far")
            .Path("west in", "west far", "west stop", legacyWestIn)
            .Path("west out", "west stop", "west far")
            .Blocks("east out", wantedBlock + 2)
            .Blocks("west out", 2)
            .Overlap("east out", wantedBlock, "west in", 0)
            .Overlap("west out", 0, "east in", 0)
            .Station("east station", "east stop")
            .Station("west station", "west stop");
}
