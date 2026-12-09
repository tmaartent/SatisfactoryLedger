using SatisfactoryLedger.World.Domain.Pipes;
using SatisfactoryLedger.World.Map;

namespace SatisfactoryLedger.World.Tests;

[Trait("Rule", "BR-A22")]
public class HeadLiftMapTests
{
    private static readonly WorldMapResponse Map = WorldMap.For(PipeTestWorld.Document);

    [Fact]
    public void A_pipe_11_m_above_the_extractor_is_near_the_limit()
    {
        Assert.Contains(PipesOf("10 wrong"), pipe => pipe.HeadLift?.Status == HeadLiftStatus.NearTheLimit);
    }

    [Fact]
    public void A_pipe_11_m_above_the_extractor_is_not_short_of_head_lift()
    {
        Assert.DoesNotContain(PipesOf("10 wrong"), pipe => pipe.HeadLift?.Status == HeadLiftStatus.ShortOfHeadLift);
    }

    [Fact]
    public void A_pipe_12_m_above_the_extractor_is_short_of_head_lift_by_how_far_its_top_is_above_the_max()
    {
        Assert.Contains(PipesOf("10 max"), pipe => pipe.HeadLift is { Status: HeadLiftStatus.ShortOfHeadLift, Metres: > 0 });
    }

    [Fact]
    public void A_snapshot_without_pump_data_gives_no_head_lift_status()
    {
        WorldMapResponse map = WorldMap.For(PipeTestWorld.Document with { Pumps = null });

        Assert.All(map.Conveyors, conveyor => Assert.Null(conveyor.HeadLift));
    }

    [Fact]
    public void A_snapshot_that_does_not_say_which_fluids_are_gases_gives_no_head_lift_status()
    {
        WorldMapResponse map = WorldMap.For(PipeTestWorld.Document with { Gases = null });

        Assert.All(map.Conveyors, conveyor => Assert.Null(conveyor.HeadLift));
    }

    [Theory]
    [InlineData(PipeTestWorld.Nitrogen, false)]
    [InlineData("Desc_Water_C", true)]
    public void An_empty_line_fed_a_gas_is_a_gas_line_and_gets_no_head_lift_status(string fed, bool hasStatus)
    {
        IReadOnlySet<string> network = PipeTestWorld.Network("20 wrong");

        WorldMapResponse map = WorldMap.For(PipeTestWorld.EmptiedAndFed("20 wrong", fed));

        Assert.Equal(hasStatus, map.Conveyors.Any(conveyor => network.Contains(conveyor.Id) && conveyor.HeadLift is not null));
    }

    private static List<MapConveyor> PipesOf(string sign)
    {
        IReadOnlySet<string> network = PipeTestWorld.Network(sign);
        return [.. Map.Conveyors.Where(conveyor => network.Contains(conveyor.Id))];
    }
}
