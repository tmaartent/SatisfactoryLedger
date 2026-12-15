using SatisfactoryLedger.World.Contracts.Pipes;

namespace SatisfactoryLedger.World.Tests;

[Trait("Rule", "BR-A22")]
public class HeadLiftMapTests
{
    private static readonly PipeResult Result = PipeTestWorld.ResultOf(PipeTestWorld.Document);

    [Fact]
    public void A_pipe_11_m_above_the_extractor_is_near_the_limit()
    {
        Assert.Contains(PipesOf("10 wrong"), pipe => pipe.Status == HeadLiftStatus.NearTheLimit);
    }

    [Fact]
    public void A_pipe_11_m_above_the_extractor_is_not_short_of_head_lift()
    {
        Assert.DoesNotContain(PipesOf("10 wrong"), pipe => pipe.Status == HeadLiftStatus.ShortOfHeadLift);
    }

    [Fact]
    public void A_pipe_12_m_above_the_extractor_is_short_of_head_lift_by_how_far_its_top_is_above_the_max()
    {
        Assert.Contains(PipesOf("10 max"), pipe => pipe is { Status: HeadLiftStatus.ShortOfHeadLift, Metres: > 0 });
    }

    [Fact]
    public void A_snapshot_without_pump_data_gives_no_head_lift_status()
    {
        PipeResult result = PipeTestWorld.ResultOf(PipeTestWorld.Document with { Pumps = null });

        Assert.Empty(result.HeadLifts);
    }

    [Fact]
    public void A_snapshot_that_does_not_say_which_fluids_are_gases_gives_no_head_lift_status()
    {
        PipeResult result = PipeTestWorld.ResultOf(PipeTestWorld.Document with { Gases = null });

        Assert.Empty(result.HeadLifts);
    }

    [Theory]
    [InlineData(PipeTestWorld.Nitrogen, false)]
    [InlineData("Desc_Water_C", true)]
    public void An_empty_line_fed_a_gas_is_a_gas_line_and_gets_no_head_lift_status(string fed, bool hasStatus)
    {
        IReadOnlySet<string> network = PipeTestWorld.Network("20 wrong");

        PipeResult result = PipeTestWorld.ResultOf(PipeTestWorld.EmptiedAndFed("20 wrong", fed));

        Assert.Equal(hasStatus, result.HeadLifts.Any(lift => network.Contains(lift.Pipe)));
    }

    private static List<PipeHeadLiftDocument> PipesOf(string sign)
    {
        IReadOnlySet<string> network = PipeTestWorld.Network(sign);
        return [.. Result.HeadLifts.Where(lift => network.Contains(lift.Pipe))];
    }
}
