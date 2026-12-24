using SatisfactoryLedger.World.Domain.Pipes;
using SatisfactoryLedger.World.Domain.Risks;

namespace SatisfactoryLedger.World.Domain.Tests.Pipes;

[Trait("Rule", "BR-A25")]
public class PumpThatLiftsNothingTests
{
    private static List<DesignRisk> LiftNothing(HandMadeLayout layout) =>
        [.. layout.Risks().Risks.Where(risk => risk.Kind == DesignRiskKind.PumpThatLiftsNothing)];

    private static HandMadeLayout StackedOnAClimb() => new HandMadeLayout()
        .Pipe("from the extractor", bottom: 0).Pump("first", at: 0, outlet: "climb").Pipe("climb", bottom: 0, top: 12)
        .Pump("second", at: 12, outlet: "on top").Pipe("on top", bottom: 12, top: 18)
        .Line("from the extractor", "first", "climb", "second", "on top")
        .Output("extractor", "from the extractor", at: 0)
        .Input("refinery", "on top", at: 18);

    private static HandMadeLayout SideBySideBeforeAClimb(params string[] pumps)
    {
        HandMadeLayout layout = new HandMadeLayout().Pipe("from the extractor", bottom: 0).Output("extractor", "from the extractor", at: 0);
        List<string> line = ["from the extractor"];
        foreach ((string pump, int index) in pumps.Select((pump, index) => (pump, index)))
        {
            string outlet = index == pumps.Length - 1 ? "climb" : $"after {pump}";
            layout.Pump(pump, at: 0, outlet: outlet);
            line.Add(pump);
            if (outlet != "climb")
            {
                layout.Pipe(outlet, bottom: 0);
                line.Add(outlet);
            }
        }

        return layout.Pipe("climb", bottom: 0, top: 15).Line([.. line, "climb"]).Input("refinery", "climb", at: 15);
    }

    private static HandMadeLayout PastOnePump(double top) => new HandMadeLayout()
        .Pipe("from the extractor", bottom: 0).Pump("pump", at: 0, outlet: "up").Pipe("up", bottom: 0, top: top)
        .Line("from the extractor", "pump", "up")
        .Output("extractor", "from the extractor", at: 0)
        .Input("refinery", "up", at: top);

    private static HandMadeLayout LevelLine(string outlet, bool powered = true) => new HandMadeLayout()
        .Pipe("from the extractor", bottom: 0).Pump("pump", at: 0, outlet: outlet, powered: powered).Pipe("to the refinery", bottom: 0)
        .Line("from the extractor", "pump", "to the refinery")
        .Output("extractor", "from the extractor", at: 0)
        .Input("refinery", "to the refinery", at: 0);

    [Fact]
    public void Of_two_pumps_stacked_on_a_climb_the_second_lifts_nothing_the_first_does_not_lift()
    {
        Assert.Equal(["second"], LiftNothing(StackedOnAClimb()).Select(part => part.Piece.Id));
    }

    [Fact]
    public void Of_two_pumps_side_by_side_before_a_climb_only_the_one_past_the_other_lifts_nothing()
    {
        Assert.Equal(["second"], LiftNothing(SideBySideBeforeAClimb("first", "second")).Select(part => part.Piece.Id));
    }

    [Fact]
    public void Of_three_pumps_in_a_row_where_one_is_enough_the_two_past_the_first_lift_nothing()
    {
        Assert.Equal(["second", "third"], LiftNothing(SideBySideBeforeAClimb("first", "second", "third")).Select(part => part.Piece.Id).Order());
    }

    [Fact]
    public void Its_number_is_the_room_left_without_it_above_the_highest_pipe_past_it()
    {
        DesignRisk second = Assert.Single(LiftNothing(StackedOnAClimb()));

        Assert.Equal([("room left without it", 2.0)], second.Numbers.Select(number => (number.Name, Math.Round(number.Metres!.Value, 6))));
        Assert.Equal(["extractor", "refinery"], second.Machines.Select(machine => machine.Id).Order());
    }

    [Fact]
    public void An_unpowered_pump_on_a_level_line_lifts_nothing_and_is_a_pump_without_power()
    {
        RiskReport<DesignRiskKind, DesignRisk> report = LevelLine(outlet: "to the refinery", powered: false).Risks();

        Assert.Contains(report.Risks, risk => risk is { Kind: DesignRiskKind.PumpWithoutPower, Piece.Id: "pump" });
        Assert.Contains(report.Risks, risk => risk is { Kind: DesignRiskKind.PumpThatLiftsNothing, Piece.Id: "pump" });
    }

    [Fact]
    public void A_pump_built_backwards_on_a_level_line_is_not_needless()
    {
        Assert.Empty(LiftNothing(LevelLine(outlet: "from the extractor")));
    }

    [Fact]
    public void A_pump_without_which_a_pipe_is_only_reached_at_the_max_head_lift_is_not_needless()
    {
        Assert.Empty(LiftNothing(PastOnePump(top: 10.5)));
    }

    [Fact]
    public void A_pump_without_which_a_pipe_is_short_of_head_lift_is_not_needless()
    {
        Assert.Empty(LiftNothing(PastOnePump(top: 15)));
    }

    [Fact]
    public void A_snapshot_that_does_not_say_which_way_pumps_push_leaves_the_kind_not_checked()
    {
        RiskReport<DesignRiskKind, DesignRisk> report = LevelLine(outlet: "to the refinery").Without(KnownPipeFacts.PumpDirection).Risks();

        Assert.DoesNotContain(report.Risks, risk => risk.Kind == DesignRiskKind.PumpThatLiftsNothing);
        Assert.Equal(DesignRiskKinds.NotCheckedBecause(KnownPipeFacts.PumpDirection), report.KindOf(DesignRiskKind.PumpThatLiftsNothing).NotCheckedBecause);
    }
}
