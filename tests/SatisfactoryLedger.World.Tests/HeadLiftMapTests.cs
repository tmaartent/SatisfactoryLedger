using SatisfactoryLedger.World.Map;

namespace SatisfactoryLedger.World.Tests;

[Trait("Rule", "BR-A22")]
public class HeadLiftMapTests
{
    private static readonly WorldMapResponse Map = WorldMap.For(PipeTestWorld.Document);

    [Fact]
    public void A_pipe_11_m_above_the_extractor_is_not_short_of_head_lift()
    {
        Assert.All(PipesOf("10 wrong"), pipe => Assert.True(pipe.HeadLiftToSpare >= 0, $"{pipe.Id}: {pipe.HeadLiftToSpare}"));
    }

    [Fact]
    public void A_pipe_12_m_above_the_extractor_is_short_of_head_lift()
    {
        Assert.Contains(PipesOf("10 max"), pipe => pipe.HeadLiftToSpare < 0);
    }

    private static List<MapConveyor> PipesOf(string sign)
    {
        IReadOnlySet<string> network = PipeTestWorld.Network(sign);
        return [.. Map.Conveyors.Where(conveyor => network.Contains(conveyor.Id))];
    }
}
