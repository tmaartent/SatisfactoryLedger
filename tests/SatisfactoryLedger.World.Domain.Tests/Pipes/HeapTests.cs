using SatisfactoryLedger.World.Domain.Pipes;

namespace SatisfactoryLedger.World.Domain.Tests.Pipes;

[Trait("Rule", "BR-A24")]
public class HeapTests
{
    private static List<DesignRisk> ServedLast(HandMadeLayout layout) =>
        [.. layout.Risks().Risks.Where(risk => risk.Kind == DesignRiskKind.MachinesPastAHeapServedLast)];

    private static HandMadeLayout Manifold(double heap) => new HandMadeLayout()
        .Pipe("feed", bottom: 10).Junction("first tee", at: 10).Pipe("header", bottom: 10).Junction("second tee", at: 10).Pipe("to the end", bottom: 10)
        .Line("feed", "first tee", "header", "second tee", "to the end")
        .Output("extractor", "feed", at: 10)
        .Input("end refinery", "to the end", at: 10)
        .TapOverAHeap("first", "first tee", heap)
        .TapOverAHeap("second", "second tee", heap);

    [Fact]
    public void Taps_over_a_heap_beside_an_end_machine_fed_level_are_each_served_last()
    {
        Assert.Equal(["first heap", "second heap"], ServedLast(Manifold(heap: 3)).Select(risk => risk.Piece.Id).Order());
    }

    [Fact]
    public void The_risk_says_how_high_the_heap_climbs_and_how_much_lower_the_other_way_is()
    {
        DesignRisk risk = ServedLast(Manifold(heap: 3)).First(risk => risk.Piece.Id == "first heap");

        Assert.Equal(
            [("climbs above the junction", 3.0), ("the other branch's way is lower by", 3.0)],
            risk.Numbers.Select(number => (number.Name, Math.Round(number.Metres!.Value, 6))));
        Assert.Equal(["end refinery", "extractor", "first refinery", "second refinery"], risk.Machines.Select(machine => machine.Id).Order());
    }

    [Theory]
    [InlineData("junction")]
    [InlineData("pump")]
    public void A_climb_up_to_a_junction_or_pump_is_reported_on_its_pipe_not_on_the_piece_it_stops_at(string stop)
    {
        HandMadeLayout layout = new HandMadeLayout()
            .Pipe("feed", bottom: 10).Junction("tee", at: 10).Pipe("level", bottom: 10).Pipe("up", bottom: 10, top: 12.9)
            .Line("feed", "tee", "level").Line("tee", "up", "top", "down")
            .Pipe("down", bottom: 10, top: 12.9)
            .Output("extractor", "feed", at: 10)
            .Input("level refinery", "level", at: 10)
            .Input("heap refinery", "down", at: 10);
        layout = stop == "pump" ? layout.Pump("top", at: 13) : layout.Junction("top", at: 13);

        Assert.Equal(["up"], ServedLast(layout).Select(risk => risk.Piece.Id));
    }

    [Fact]
    public void Taps_that_all_climb_the_same_with_no_level_end_share_evenly()
    {
        HandMadeLayout layout = new HandMadeLayout()
            .Pipe("feed", bottom: 10).Junction("first tee", at: 10).Pipe("header", bottom: 10)
            .Line("feed", "first tee", "header")
            .Output("extractor", "feed", at: 10)
            .TapOverAHeap("first", "first tee", heap: 3)
            .TapOverAHeap("second", "header", heap: 3);

        Assert.Empty(ServedLast(layout));
    }

    [Theory]
    [InlineData(0.9)]
    [InlineData(8)]
    [InlineData(13)]
    public void A_heap_under_a_metre_or_of_eight_metres_and_more_is_not_reported(double heap)
    {
        Assert.Empty(ServedLast(Manifold(heap)));
    }

    [Fact]
    public void A_branch_that_climbs_and_stays_up_is_a_riser()
    {
        HandMadeLayout layout = new HandMadeLayout()
            .Pipe("feed", bottom: 10).Junction("tee", at: 10).Pipe("level", bottom: 10).Pipe("riser", bottom: 10, top: 13)
            .Line("feed", "tee", "level").Line("tee", "riser")
            .Output("extractor", "feed", at: 10)
            .Input("level refinery", "level", at: 10)
            .Input("upper refinery", "riser", at: 13);

        Assert.Empty(ServedLast(layout));
    }

    [Fact]
    public void A_heap_on_a_gas_line_is_not_checked()
    {
        HandMadeLayout layout = new HandMadeLayout()
            .Pipe("feed", bottom: 10, gas: true).Junction("tee", at: 10, gas: true).Pipe("level", bottom: 10, gas: true)
            .Pipe("up", bottom: 10, top: 13, gas: true).Pipe("down", bottom: 10, top: 13, gas: true)
            .Line("feed", "tee", "level").Line("tee", "up", "down")
            .Output("extractor", "feed", at: 10)
            .Input("level blender", "level", at: 10)
            .Input("heap blender", "down", at: 10);

        Assert.Empty(ServedLast(layout));
    }
}
