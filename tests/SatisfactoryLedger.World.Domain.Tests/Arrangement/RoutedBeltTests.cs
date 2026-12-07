using SatisfactoryLedger.World.Domain.Arrangement;

namespace SatisfactoryLedger.World.Domain.Tests.Arrangement;

[Trait("Rule", "BR-O2")]
public class RoutedBeltTests
{
    [Fact]
    public void Its_lifts_are_where_it_turns_four_metres_or_more_up_or_down()
    {
        var belt = new RoutedBelt(
            "smelting",
            "plates",
            [new(0, 0), new(3, 0), new(3, 3), new(6, 3), new(6, 0)],
            LeavesFloor: false,
            Pipe: false,
            Levels: [0, 1, 3, 0],
            Index: 0,
            LastResortCrossings: []);

        Assert.Equal([new FloorSquare(3, 3), new FloorSquare(6, 3)], belt.Lifts);
    }
}
