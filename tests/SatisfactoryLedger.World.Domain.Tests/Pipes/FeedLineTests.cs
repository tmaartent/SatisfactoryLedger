using SatisfactoryLedger.World.Domain.Pipes;

namespace SatisfactoryLedger.World.Domain.Tests.Pipes;

[Trait("Rule", "BR-A24")]
public class FeedLineTests
{
    private static List<(string Piece, double? Dip)> FeedPipesBelowTheInput(HandMadeLayout layout) =>
    [
        .. layout.Risks().Risks
            .Where(risk => risk.Kind == DesignRiskKind.FeedPipeBelowTheInput)
            .Select(risk => (risk.Piece.Id, risk.Numbers.Single().Metres)),
    ];

    [Fact]
    public void A_feed_line_dipping_two_metres_between_two_inputs_at_one_height_is_a_feed_pipe_below_the_input()
    {
        HandMadeLayout layout = new HandMadeLayout()
            .Pipe("to the first", bottom: 10).Pipe("dip", bottom: 8).Pipe("to the second", bottom: 10)
            .Line("to the first", "dip", "to the second")
            .Input("first refinery", "to the first", at: 10)
            .Input("second refinery", "to the second", at: 10);

        Assert.Equal([("dip", 2)], FeedPipesBelowTheInput(layout));
    }

    [Fact]
    public void A_riser_into_a_level_feed_line_is_left_to_head_lift()
    {
        HandMadeLayout layout = new HandMadeLayout()
            .Pipe("riser", bottom: 0).Junction("tee").Pipe("to the first", bottom: 10).Pipe("to the second", bottom: 10)
            .Line("riser", "tee", "to the first").Line("tee", "to the second")
            .Output("extractor", "riser", at: 0)
            .Input("first refinery", "to the first", at: 10)
            .Input("second refinery", "to the second", at: 10);

        Assert.Empty(FeedPipesBelowTheInput(layout));
    }

    [Fact]
    public void Inputs_within_a_metre_of_each_other_in_height_are_one_feed_line()
    {
        HandMadeLayout layout = new HandMadeLayout()
            .Pipe("to the first", bottom: 10).Pipe("dip", bottom: 9.5).Pipe("to the second", bottom: 10.8)
            .Line("to the first", "dip", "to the second")
            .Input("first refinery", "to the first", at: 10)
            .Input("second refinery", "to the second", at: 10.8);

        Assert.Equal([("dip", 1.3)], [.. FeedPipesBelowTheInput(layout).Select(risk => (risk.Piece, Math.Round(risk.Dip!.Value, 6)))]);
    }

    [Fact]
    public void Inputs_more_than_a_metre_apart_in_height_are_not_one_feed_line()
    {
        HandMadeLayout layout = new HandMadeLayout()
            .Pipe("to the first", bottom: 10).Pipe("between", bottom: 8.5).Pipe("to the second", bottom: 12)
            .Line("to the first", "between", "to the second")
            .Input("first refinery", "to the first", at: 10)
            .Input("second refinery", "to the second", at: 12);

        Assert.Empty(FeedPipesBelowTheInput(layout));
    }

    [Fact]
    public void A_feed_line_running_a_metre_below_the_inputs_is_within_the_tolerance()
    {
        HandMadeLayout layout = new HandMadeLayout()
            .Pipe("to the first", bottom: 10).Pipe("dip", bottom: 9).Pipe("to the second", bottom: 10)
            .Line("to the first", "dip", "to the second")
            .Input("first refinery", "to the first", at: 10)
            .Input("second refinery", "to the second", at: 10);

        Assert.Empty(FeedPipesBelowTheInput(layout));
    }

    [Fact]
    public void A_piece_on_several_feed_lines_is_reported_once_with_its_deepest_dip()
    {
        HandMadeLayout layout = new HandMadeLayout()
            .Pipe("to the first", bottom: 10).Pipe("dip", bottom: 8).Junction("tee").Pipe("to the second", bottom: 10.5).Pipe("to the third", bottom: 10.9)
            .Line("to the first", "dip", "tee", "to the second").Line("tee", "to the third")
            .Input("first refinery", "to the first", at: 10)
            .Input("second refinery", "to the second", at: 10.5)
            .Input("third refinery", "to the third", at: 10.9);

        Assert.Equal([("dip", 2.9)], [.. FeedPipesBelowTheInput(layout).Select(risk => (risk.Piece, Math.Round(risk.Dip!.Value, 6)))]);
    }

    [Fact]
    public void A_gas_line_is_not_checked()
    {
        HandMadeLayout layout = new HandMadeLayout()
            .Pipe("to the first", bottom: 10, gas: true).Pipe("dip", bottom: 8, gas: true).Pipe("to the second", bottom: 10, gas: true)
            .Line("to the first", "dip", "to the second")
            .Input("first blender", "to the first", at: 10)
            .Input("second blender", "to the second", at: 10);

        Assert.Empty(FeedPipesBelowTheInput(layout));
    }
}
