using SatisfactoryLedger.World.Contracts.Pipes;
using SatisfactoryLedger.World.Contracts.Risks;
using SatisfactoryLedger.World.Snapshots;

using PipeDesignRisks = SatisfactoryLedger.World.Contracts.Risks.RiskReportResult<
    SatisfactoryLedger.World.Contracts.Pipes.DesignRiskKind,
    SatisfactoryLedger.World.Contracts.Pipes.DesignRiskOrder,
    SatisfactoryLedger.World.Contracts.Pipes.PipeDesignRiskDocument>;

namespace SatisfactoryLedger.World.Tests;

[Trait("Rule", "BR-A24")]
public class DesignRisksTests
{
    private static readonly PipeDesignRisks Report = PipeTestWorld.DesignRisksOf(PipeTestWorld.Document);

    [Theory]
    [InlineData("6 Wrong", true)]
    [InlineData("6 Right", false)]
    public void A_pump_with_no_power_line_is_a_design_risk(string sign, bool hits)
    {
        IReadOnlySet<string> network = PipeTestWorld.Network(sign);

        Assert.Equal(hits, Report.Risks.Any(risk => risk.Kind == DesignRiskKind.PumpWithoutPower && network.Contains(risk.Piece)));
    }

    [Theory]
    [InlineData("14 wrong", DesignRiskKind.PumpBuiltBackwards, true)]
    [InlineData("14 right", DesignRiskKind.PumpBuiltBackwards, false)]
    [InlineData("21 wrong", DesignRiskKind.ValveBuiltBackwards, true)]
    [InlineData("21 right", DesignRiskKind.ValveBuiltBackwards, false)]
    public void A_pump_or_valve_that_points_towards_where_the_fluid_comes_from_is_built_backwards(string sign, DesignRiskKind kind, bool hits)
    {
        IReadOnlySet<string> network = PipeTestWorld.Network(sign);

        Assert.Equal(hits, Report.Risks.Any(risk => risk.Kind == kind && network.Contains(risk.Piece)));
    }

    [Fact]
    public void A_design_risk_names_the_buildings_at_its_network_s_pipe_ends()
    {
        PipeDesignRiskDocument pump = PumpOf("6 Wrong");

        Assert.Equal(["Build_Packager_C", "Build_WaterPump_C"], pump.Machines.Select(machine => machine.ClassName).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void A_design_risk_says_which_building_its_piece_is()
    {
        Assert.All(Report.Risks, risk => Assert.Equal(
            PipeTestWorld.Document.Buildables.Single(buildable => buildable.Id == risk.Piece).ClassName, risk.PieceClassName));
    }

    [Fact]
    public void A_design_risk_on_a_network_with_a_machine_on_it_is_connected()
    {
        Assert.False(PumpOf("6 Wrong").Unused);
    }

    [Fact]
    public void Each_kind_has_a_title_a_summary_of_the_manual_its_pages_its_order_and_how_often_it_hits()
    {
        RiskKindDocument<DesignRiskKind, DesignRiskOrder> pump = Assert.Single(Report.Kinds, kind => kind.Kind == DesignRiskKind.PumpWithoutPower);

        Assert.Equal(
            ("A pump without power", "Pipeline Manual, pp. 5, 7", DesignRiskOrder.StopsTheFlow, 1, null),
            (pump.Title, pump.Source, pump.Order, pump.Count, pump.NotCheckedBecause));
        Assert.NotEmpty(pump.Summary);
    }

    [Fact]
    public void A_snapshot_from_before_pump_power_was_read_leaves_the_check_out()
    {
        PipeDesignRisks report = PipeTestWorld.DesignRisksOf(ImportedInVersion15());

        Assert.DoesNotContain(report.Risks, risk => risk.Kind == DesignRiskKind.PumpWithoutPower);
        Assert.NotNull(Assert.Single(report.Kinds, kind => kind.Kind == DesignRiskKind.PumpWithoutPower).NotCheckedBecause);
    }

    [Theory]
    [InlineData("20 wrong", DesignRiskKind.BuffersInARow, true)]
    [InlineData("20 Right", DesignRiskKind.BuffersInARow, false)]
    [InlineData("23a wrong", DesignRiskKind.SplitWithAnUnlimitedBranch, true)]
    [InlineData("23a right", DesignRiskKind.SplitWithAnUnlimitedBranch, false)]
    [InlineData("23b wrong", DesignRiskKind.SplitWithAnUnlimitedBranch, true)]
    [InlineData("23b right", DesignRiskKind.SplitWithAnUnlimitedBranch, false)]
    public void Buffers_in_a_row_and_a_split_with_an_unlimited_branch_are_design_risks(string sign, DesignRiskKind kind, bool hits)
    {
        IReadOnlySet<string> network = PipeTestWorld.Network(sign);

        Assert.Equal(hits, Report.Risks.Any(risk => risk.Kind == kind && network.Contains(risk.Piece)));
    }

    [Fact]
    public void A_split_whose_valves_let_through_less_than_is_put_in_says_both()
    {
        IReadOnlySet<string> network = PipeTestWorld.Network("23b wrong");
        PipeDesignRiskDocument split = Assert.Single(Report.Risks, risk => risk.Kind == DesignRiskKind.SplitWithAnUnlimitedBranch && network.Contains(risk.Piece));

        Assert.Equal([("valve limits", 100.0, "m³/min"), ("put in", 240.0, "m³/min")], split.Numbers.Select(number => (number.Name, Math.Round(number.Value, 1), number.Unit)));
    }

    [Fact]
    public void Buffers_in_a_row_on_a_gas_line_are_not_flagged()
    {
        IReadOnlySet<string> network = PipeTestWorld.Network("20 wrong");
        SnapshotDocument gas = PipeTestWorld.Document with
        {
            Gases = [.. PipeTestWorld.Document.Gases ?? [], "Desc_NitrogenGas_C"],
            Buildables = [.. PipeTestWorld.Document.Buildables.Select(buildable => network.Contains(buildable.Id) && buildable.Curve is { Count: > 0 }
                ? buildable with { Contents = new Dictionary<string, decimal> { ["Desc_NitrogenGas_C"] = 1 } }
                : buildable)],
        };

        Assert.DoesNotContain(PipeTestWorld.DesignRisksOf(gas).Risks, risk => risk.Kind == DesignRiskKind.BuffersInARow && network.Contains(risk.Piece));
    }

    [Fact]
    public void An_empty_network_fed_a_gas_is_a_gas_line_so_only_a_gas_line_s_own_kind_is_reported_on_it()
    {
        IReadOnlySet<string> network = PipeTestWorld.Network("20 wrong");

        PipeDesignRisks report = PipeTestWorld.DesignRisksOf(PipeTestWorld.EmptiedAndFed("20 wrong", PipeTestWorld.Nitrogen));

        Assert.Equal([DesignRiskKind.BufferOnAGasLine], KindsOn(network, report));
    }

    [Fact]
    public void An_empty_network_fed_by_a_machine_whose_recipe_puts_out_a_gas_is_a_gas_line()
    {
        IReadOnlySet<string> network = PipeTestWorld.Network("20 wrong");

        PipeDesignRisks report = PipeTestWorld.DesignRisksOf(PipeTestWorld.EmptiedAndFedByAMachineMakingNitrogen("20 wrong"));

        Assert.Equal([DesignRiskKind.BufferOnAGasLine], KindsOn(network, report));
    }

    [Fact]
    public void An_empty_network_fed_both_a_gas_and_a_liquid_counts_as_a_gas_line()
    {
        IReadOnlySet<string> network = PipeTestWorld.Network("20 wrong");

        PipeDesignRisks report = PipeTestWorld.DesignRisksOf(PipeTestWorld.EmptiedAndFed("20 wrong", PipeTestWorld.Nitrogen, "Desc_Water_C"));

        Assert.Equal([DesignRiskKind.BufferOnAGasLine], KindsOn(network, report));
    }

    [Theory]
    [InlineData("Desc_Water_C")]
    [InlineData]
    public void An_empty_network_fed_a_liquid_or_nothing_is_a_liquid_line(params string[] fluids)
    {
        IReadOnlySet<string> network = PipeTestWorld.Network("6 Wrong");

        PipeDesignRisks report = PipeTestWorld.DesignRisksOf(PipeTestWorld.EmptiedAndFed("6 Wrong", fluids));

        Assert.Contains(report.Risks, risk => risk.Kind == DesignRiskKind.PumpWithoutPower && network.Contains(risk.Piece));
    }

    [Theory]
    [InlineData("10 wrong", true)]
    [InlineData("10 right", false)]
    [InlineData("10 max", false)]
    public void A_pipe_between_the_design_and_the_max_head_lift_is_near_the_limit(string sign, bool hits)
    {
        IReadOnlySet<string> network = PipeTestWorld.Network(sign);

        Assert.Equal(hits, Report.Risks.Any(risk => risk.Kind == DesignRiskKind.NearTheLimit && network.Contains(risk.Piece)));
    }

    [Theory]
    [InlineData("10 max", true)]
    [InlineData("10 wrong", false)]
    public void A_pipe_whose_top_is_above_the_max_head_lift_is_short_of_head_lift(string sign, bool hits)
    {
        IReadOnlySet<string> network = PipeTestWorld.Network(sign);

        Assert.Equal(hits, Report.Risks.Any(risk => risk.Kind == DesignRiskKind.ShortOfHeadLift && network.Contains(risk.Piece)));
    }

    [Fact]
    public void The_pipes_short_of_head_lift_are_the_ones_the_map_draws_short()
    {
        IEnumerable<string> onTheMap = PipeTestWorld.ResultOf(PipeTestWorld.Document).HeadLifts
            .Where(lift => lift.Status == HeadLiftStatus.ShortOfHeadLift)
            .Select(lift => lift.Pipe);

        Assert.Equal(onTheMap.Order(), Report.Risks.Where(risk => risk.Kind == DesignRiskKind.ShortOfHeadLift).Select(risk => risk.Piece).Order());
    }

    [Fact]
    public void The_pipes_short_of_head_lift_with_nitrogen_known_as_a_gas_are_the_ten_the_map_drew_short_before_the_status()
    {
        string[] drawnShort =
        [
            "Persistent_Level:PersistentLevel.Build_PipelineMK2_C_2147135140",
            "Persistent_Level:PersistentLevel.Build_PipelineMK2_C_2146429506",
            "Persistent_Level:PersistentLevel.Build_PipelineMK2_C_2146424472",
            "Persistent_Level:PersistentLevel.Build_PipelineMK2_C_2146422409",
            "Persistent_Level:PersistentLevel.Build_PipelineMK2_C_2146413715",
            "Persistent_Level:PersistentLevel.Build_PipelineMK2_C_2147298760",
            "Persistent_Level:PersistentLevel.Build_PipelineMK2_C_2147152226",
            "Persistent_Level:PersistentLevel.Build_PipelineMK2_C_2147234272",
            "Persistent_Level:PersistentLevel.Build_PipelineMK2_C_2147225620",
            "Persistent_Level:PersistentLevel.Build_PipelineMK2_C_2147108696",
        ];

        PipeDesignRisks report = PipeTestWorld.DesignRisksOf(PipeTestWorld.Document with
        {
            Gases = [.. PipeTestWorld.Document.Gases ?? [], "Desc_NitrogenGas_C"],
        });

        Assert.Equal(
            drawnShort.Order(),
            report.Risks.Where(risk => risk.Kind == DesignRiskKind.ShortOfHeadLift).Select(risk => risk.Piece).Order());
    }

    [Fact]
    public void Short_of_head_lift_has_its_title_summary_and_page()
    {
        RiskKindDocument<DesignRiskKind, DesignRiskOrder> kind = Assert.Single(Report.Kinds, kind => kind.Kind == DesignRiskKind.ShortOfHeadLift);

        Assert.Equal(("Short of head lift", "Pipeline Manual, p. 5", null), (kind.Title, kind.Source, kind.NotCheckedBecause));
        Assert.Equal("Fluid can't get over this pipe: its top is above where the fluid's push runs out.", kind.Summary);
    }

    [Theory]
    [InlineData("17 wrong", true)]
    [InlineData("18 wrong", true)]
    [InlineData("17 right", false)]
    public void A_buffer_whose_top_is_above_the_reach_at_the_max_is_too_high_to_fill(string sign, bool hits)
    {
        IReadOnlySet<string> network = PipeTestWorld.Network(sign);

        Assert.Equal(hits, Report.Risks.Any(risk => risk.Kind == DesignRiskKind.BufferTooHighToFill && network.Contains(risk.Piece)));
    }

    [Fact]
    public void A_pipe_near_the_limit_says_how_much_height_is_left_before_the_max()
    {
        IReadOnlySet<string> network = PipeTestWorld.Network("10 wrong");

        Assert.All(
            Report.Risks.Where(risk => risk.Kind == DesignRiskKind.NearTheLimit && network.Contains(risk.Piece)),
            risk => Assert.Equal(("height left", 0.0, "m"), (Assert.Single(risk.Numbers).Name, Math.Round(risk.Numbers[0].Value, 1), risk.Numbers[0].Unit)));
    }

    [Fact]
    public void A_pump_without_power_says_how_many_pipes_only_it_lifts()
    {
        PipeDesignRiskDocument pump = PumpOf("6 Wrong");

        var lifted = Assert.Single(pump.Numbers);
        Assert.Equal(("pipe only unpowered pumps lift", 1.0, (string?)null), (lifted.Name, lifted.Value, lifted.Unit));
    }

    [Theory]
    [InlineData("24+32 wrong", true)]
    [InlineData("24+32 right", false)]
    [InlineData("24+32 under 600", false)]
    public void A_full_mk2_line_into_several_machines_without_a_loop_back_is_a_design_risk(string sign, bool hits)
    {
        IReadOnlySet<string> network = PipeTestWorld.Network(sign);

        Assert.Equal(hits, Report.Risks.Any(risk => risk.Kind == DesignRiskKind.FullLineWithNoLoopBack && network.Contains(risk.Piece)));
    }

    [Theory]
    [InlineData("6 Wrong", true)]
    [InlineData("20 Right", true)]
    [InlineData("21 right", true)]
    [InlineData("30 right", false)]
    public void A_feed_line_dipping_more_than_a_metre_below_its_inputs_is_a_feed_pipe_below_the_input(string sign, bool hits)
    {
        IReadOnlySet<string> network = PipeTestWorld.Network(sign);

        Assert.Equal(hits, Report.Risks.Any(risk => risk.Kind == DesignRiskKind.FeedPipeBelowTheInput && network.Contains(risk.Piece)));
    }

    [Theory]
    [InlineData("OF 0", false)]
    [InlineData("OF 2", true)]
    [InlineData("OF 4", true)]
    [InlineData("OF 8", false)]
    [InlineData("OF 13", false)]
    [InlineData("VOP", false)]
    public void A_branch_over_a_heap_under_eight_metres_beside_a_lower_branch_is_served_last(string sign, bool hits)
    {
        IReadOnlySet<string> network = PipeTestWorld.Network(sign);

        Assert.Equal(hits, Report.Risks.Any(risk => risk.Kind == DesignRiskKind.MachinesPastAHeapServedLast && network.Contains(risk.Piece)));
    }

    [Theory]
    [InlineData("OF 2", 2.0)]
    [InlineData("OF 4", 4.0)]
    public void A_heap_is_reported_on_its_crown_with_how_high_it_climbs(string sign, double climbs)
    {
        Dictionary<string, BuildableDocument> byId = PipeTestWorld.Document.Buildables.ToDictionary(buildable => buildable.Id, StringComparer.Ordinal);
        IReadOnlySet<string> network = PipeTestWorld.Network(sign);
        PipeDesignRiskDocument heap = Assert.Single(Report.Risks, risk => risk.Kind == DesignRiskKind.MachinesPastAHeapServedLast && network.Contains(risk.Piece));
        string crown = network.Select(id => byId[id]).Where(piece => piece.Curve is { Count: > 0 }).MaxBy(piece => piece.Curve!.Min(point => point.Location.Z))!.Id;

        Assert.Equal(crown, heap.Piece);
        Assert.Equal([("climbs above the junction", climbs, "m"), ("the other branch's way is lower by", climbs, "m")], heap.Numbers.Select(number => (number.Name, number.Value, number.Unit)));
    }

    [Fact]
    public void A_design_risk_on_a_network_with_only_stations_and_buffers_is_unconnected()
    {
        IReadOnlySet<string> networks = PipeTestWorld.Networks("FFP Idle");
        List<PipeDesignRiskDocument> below = [.. Report.Risks.Where(risk => risk.Kind == DesignRiskKind.FeedPipeBelowTheInput && networks.Contains(risk.Piece))];

        Assert.NotEmpty(below);
        Assert.All(below, risk => Assert.True(risk.Unused));
    }

    [Theory]
    [InlineData("7 Wrong", true)]
    [InlineData("7 right", false)]
    public void A_fluid_buffer_on_a_gas_line_is_a_design_risk(string sign, bool hits)
    {
        IReadOnlySet<string> network = PipeTestWorld.Networks(sign);
        PipeDesignRisks report = PipeTestWorld.DesignRisksOf(PipeTestWorld.Document with { Gases = ["Desc_NitrogenGas_C"] });

        Assert.Equal(hits, report.Risks.Any(risk => risk.Kind == DesignRiskKind.BufferOnAGasLine && network.Contains(risk.Piece)));
    }

    [Theory]
    [InlineData("byproduct VIP top", true)]
    [InlineData("byproduct VIP level", true)]
    [InlineData("byproduct VIP right", false)]
    [InlineData("33 Wrong", true)]
    public void A_secondary_output_that_does_not_enter_its_junction_lowest_is_a_design_risk(string sign, bool hits)
    {
        IReadOnlySet<string> network = PipeTestWorld.Networks(sign);

        Assert.Equal(hits, Report.Risks.Any(risk => risk.Kind == DesignRiskKind.SecondaryOutputNotAtTheBottom && network.Contains(risk.Piece)));
    }

    [Theory]
    [InlineData("byproduct VIP top", SecondaryOutputPlacement.ComesLast)]
    [InlineData("byproduct VIP level", SecondaryOutputPlacement.SharesEvenly)]
    public void A_secondary_output_higher_comes_last_and_level_shares_evenly(string sign, SecondaryOutputPlacement placement)
    {
        IReadOnlySet<string> network = PipeTestWorld.Networks(sign);
        PipeDesignRiskDocument risk = Assert.Single(Report.Risks, risk => risk.Kind == DesignRiskKind.SecondaryOutputNotAtTheBottom && network.Contains(risk.Piece));

        Assert.Equal(placement, risk.Placement);
    }

    [Theory]
    [InlineData("33 Wrong", true)]
    [InlineData("33 right", false)]
    [InlineData("byproduct VIP level", false)]
    public void A_secondary_output_sharing_a_line_that_is_put_more_into_than_taken_is_fed_back(string sign, bool hits)
    {
        IReadOnlySet<string> network = PipeTestWorld.Networks(sign);

        Assert.Equal(hits, Report.Risks.Any(risk => risk.Kind == DesignRiskKind.SecondaryOutputFedBack && network.Contains(risk.Piece)));
    }

    [Fact]
    public void A_secondary_output_fed_back_on_a_gas_line_is_not_flagged()
    {
        IReadOnlySet<string> network = PipeTestWorld.Networks("33 Wrong");
        SnapshotDocument gas = PipeTestWorld.Document with
        {
            Gases = [.. PipeTestWorld.Document.Gases ?? [], "Desc_NitrogenGas_C"],
            Buildables = [.. PipeTestWorld.Document.Buildables.Select(buildable => network.Contains(buildable.Id) && buildable.IsPipePiece
                ? buildable with { Contents = new Dictionary<string, decimal> { ["Desc_NitrogenGas_C"] = 1 } }
                : buildable)],
        };

        Assert.DoesNotContain(PipeTestWorld.DesignRisksOf(gas).Risks, risk => risk.Kind == DesignRiskKind.SecondaryOutputFedBack && network.Contains(risk.Piece));
    }

    [Fact]
    public void A_pump_without_power_built_backwards_is_both()
    {
        IReadOnlySet<string> network = PipeTestWorld.Network("14 wrong");
        SnapshotDocument unpowered = PipeTestWorld.Document with
        {
            Buildables = [.. PipeTestWorld.Document.Buildables.Select(buildable => network.Contains(buildable.Id) && buildable.HasPowerConnection is not null
                ? buildable with { HasPowerConnection = false }
                : buildable)],
        };

        PipeDesignRisks report = PipeTestWorld.DesignRisksOf(unpowered);

        Assert.Equal(
            [DesignRiskKind.PumpWithoutPower, DesignRiskKind.PumpBuiltBackwards],
            report.Risks.Where(risk => network.Contains(risk.Piece) && risk.Kind is DesignRiskKind.PumpWithoutPower or DesignRiskKind.PumpBuiltBackwards).Select(risk => risk.Kind));
    }

    [Fact]
    public void A_snapshot_that_knows_which_way_pumps_push_but_not_valves_checks_only_the_pumps()
    {
        PipeDesignRisks report = PipeTestWorld.DesignRisksOf(ImportedInVersion15());

        Assert.Null(Assert.Single(report.Kinds, kind => kind.Kind == DesignRiskKind.PumpBuiltBackwards).NotCheckedBecause);
        Assert.NotNull(Assert.Single(report.Kinds, kind => kind.Kind == DesignRiskKind.ValveBuiltBackwards).NotCheckedBecause);
    }

    [Fact]
    public void A_kind_not_checked_says_which_fact_the_snapshot_lacks()
    {
        PipeDesignRisks report = PipeTestWorld.DesignRisksOf(ImportedInVersion15());

        Assert.Equal(
            "The snapshot doesn't say which pumps have power or which way its valves point: import the save again to check this.",
            Assert.Single(report.Kinds, kind => kind.Kind == DesignRiskKind.SplitWithAnUnlimitedBranch).NotCheckedBecause);
        Assert.Null(Assert.Single(report.Kinds, kind => kind.Kind == DesignRiskKind.NearTheLimit).NotCheckedBecause);
    }

    [Fact]
    public void A_snapshot_that_does_not_say_which_fluids_are_gases_checks_only_the_kinds_that_do_not_leave_out_gas_lines()
    {
        PipeDesignRisks report = PipeTestWorld.DesignRisksOf(PipeTestWorld.Document with { Gases = null });

        Assert.Equal(
            [DesignRiskKind.PumpBuiltBackwards, DesignRiskKind.ValveBuiltBackwards, DesignRiskKind.SplitWithAnUnlimitedBranch],
            report.Kinds.Where(kind => kind.NotCheckedBecause is null).Select(kind => kind.Kind).Order());
        Assert.All(
            report.Kinds.Where(kind => kind.NotCheckedBecause is not null),
            kind => Assert.Equal("The snapshot doesn't say which fluids are gases: import the save again to check this.", kind.NotCheckedBecause));
        Assert.Equal(13, report.Kinds.Count(kind => kind.NotCheckedBecause is not null));
        Assert.All(report.Risks, risk => Assert.Contains(risk.Kind, new[] { DesignRiskKind.PumpBuiltBackwards, DesignRiskKind.ValveBuiltBackwards, DesignRiskKind.SplitWithAnUnlimitedBranch }));
    }

    [Fact]
    public void A_kind_that_lacks_pump_data_and_gases_names_both_in_one_reason()
    {
        PipeDesignRisks report = PipeTestWorld.DesignRisksOf(PipeTestWorld.Document with { Pumps = null, Gases = null });

        Assert.Equal(
            "The snapshot doesn't say which way its pumps push, nor which fluids are gases: import the save again to check this.",
            Assert.Single(report.Kinds, kind => kind.Kind == DesignRiskKind.ShortOfHeadLift).NotCheckedBecause);
        Assert.Equal(
            "The snapshot doesn't say which way its pumps push: import the save again to check this.",
            Assert.Single(report.Kinds, kind => kind.Kind == DesignRiskKind.PumpBuiltBackwards).NotCheckedBecause);
    }

    [Fact]
    public void A_design_risk_says_where_its_piece_stands_in_metres()
    {
        PipeDesignRiskDocument pump = PumpOf("6 Wrong");
        PositionDocument stands = PipeTestWorld.Document.Buildables.Single(buildable => buildable.Id == pump.Piece).Position!;

        Assert.Equal(new PipePositionDocument(stands.X / 100, stands.Y / 100, stands.Z / 100), pump.Position);
    }

    [Fact]
    public void A_design_risk_on_a_piece_with_no_place_in_the_world_fails_loudly()
    {
        string pump = PumpOf("6 Wrong").Piece;
        SnapshotDocument placeless = PipeTestWorld.Document with
        {
            Buildables = [.. PipeTestWorld.Document.Buildables.Select(buildable => buildable.Id == pump ? buildable with { Position = null } : buildable)],
        };

        Assert.Throws<InvalidOperationException>(() => PipeTestWorld.ResultOf(placeless));
    }

    private static List<DesignRiskKind> KindsOn(IReadOnlySet<string> network, PipeDesignRisks report) =>
        [.. report.Risks.Where(risk => network.Contains(risk.Piece)).Select(risk => risk.Kind).Distinct()];

    private static SnapshotDocument ImportedInVersion15() => PipeTestWorld.Document with
    {
        Buildables =
        [
            .. PipeTestWorld.Document.Buildables.Select(buildable => buildable.ClassName == "Build_Valve_C"
                ? buildable with { PumpsInto = null, FlowLimit = null }
                : buildable with { HasPowerConnection = null }),
        ],
    };

    private static PipeDesignRiskDocument PumpOf(string sign)
    {
        IReadOnlySet<string> network = PipeTestWorld.Network(sign);
        return Assert.Single(Report.Risks, risk => risk.Kind == DesignRiskKind.PumpWithoutPower && network.Contains(risk.Piece));
    }
}
