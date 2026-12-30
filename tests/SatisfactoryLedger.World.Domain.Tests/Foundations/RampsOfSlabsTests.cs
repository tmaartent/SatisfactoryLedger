using SatisfactoryLedger.World.Domain.Foundations;

using static SatisfactoryLedger.World.Domain.Tests.Foundations.Pieces;

namespace SatisfactoryLedger.World.Domain.Tests.Foundations;

[Trait("Rule", "BR-W15")]
public class RampsOfSlabsTests
{
    private const int Lower = 0;
    private const int Upper = 1;

    [Fact]
    public void A_ramp_goes_with_the_slab_at_its_foot_and_never_joins_two()
    {
        Assert.Equal([Lower, Lower, Upper], SlabsOf([Ramp(), Foundation(x: 800), Foundation(x: -800, top: 400)]));
    }

    [Fact]
    public void A_ramp_without_a_slab_at_its_foot_goes_with_the_slab_at_its_top()
    {
        Assert.Equal([0, 0], SlabsOf([Ramp(), Foundation(x: -800, top: 400)]));
    }

    [Fact]
    public void A_ramp_on_its_own_has_no_slab()
    {
        Assert.Equal([null], SlabsOf([Ramp()]));
    }

    [Fact]
    public void A_ramp_beside_a_slab_does_not_go_with_it()
    {
        Assert.Equal([null, 0], SlabsOf([Ramp(), Foundation(y: 800, top: 200)]));
    }

    [Fact]
    public void A_ramp_that_stands_on_a_slab_goes_with_it()
    {
        Assert.Equal([0, 0], SlabsOf([Ramp(), Foundation()]));
    }

    [Fact]
    public void A_ramp_with_its_foot_at_two_slabs_goes_with_the_one_it_shares_most_of_its_edge_with()
    {
        Assert.Equal([Upper, Lower, Upper], SlabsOf([Ramp(), Foundation(x: 800, y: -600), Foundation(x: 800, y: 210)]));
    }

    [Fact]
    public void Ramps_in_a_row_all_go_with_the_slab_at_the_bottom()
    {
        Assert.Equal(
            [Lower, Lower, Lower, Lower, Upper],
            SlabsOf([Ramp(x: -1600, foot: 800), Ramp(), Ramp(x: -800, foot: 400), Foundation(x: 800), Foundation(x: -2400, top: 1200)]));
    }

    [Fact]
    public void Ramps_in_a_row_without_a_slab_at_the_bottom_go_with_the_one_at_the_top()
    {
        Assert.Equal([0, 0, 0], SlabsOf([Ramp(), Ramp(x: -800, foot: 400), Foundation(x: -1600, top: 800)]));
    }

    [Fact]
    public void A_support_halfway_ramps_in_a_row_does_not_take_them_from_the_slab_at_the_bottom()
    {
        Assert.Equal([Lower, Lower, Lower, Upper], SlabsOf([Ramp(), Ramp(x: -800, foot: 400), Foundation(x: 800), Foundation(x: -800, top: 400)]));
    }

    [Fact]
    public void Every_ramp_a_flight_starts_with_goes_with_the_slab_at_the_foot_of_one_of_them()
    {
        FoundationPiece[] flight = [Ramp(), Ramp(y: 800), Ramp(x: -800, y: 400, foot: 400), Foundation(x: 800, y: 800)];

        Assert.Equal([0, 0, 0, 0], SlabsOf(flight));
    }

    [Fact]
    public void A_flight_is_not_changed_by_a_ramp_elsewhere()
    {
        FoundationPiece[] flight = [Ramp(), Ramp(y: 800), Ramp(x: -800, y: 400, foot: 400), Foundation(x: 800, y: 800)];
        FoundationPiece[] elsewhere = [Ramp(x: 9000, foot: 2000), Foundation(x: 8200, top: 2400)];

        Assert.Equal([0, 0, 0, 0, 1, 1], SlabsOf([.. flight, .. elsewhere]));
    }

    [Fact]
    public void A_flight_with_a_slab_at_its_bottom_does_not_go_with_the_one_at_the_top_of_a_ramp_beside_it()
    {
        Assert.Equal(
            [Lower, Lower, Lower, Lower, Lower, Upper],
            SlabsOf(
            [
                Ramp(), Ramp(y: 800), Ramp(x: -800, y: 600, foot: 400), Ramp(x: -800, y: -200, foot: 400),
                Foundation(x: 800, y: 800), Foundation(x: -1600, y: -200, top: 800),
            ]));
    }

    [Fact]
    public void A_flight_with_slabs_at_two_feet_joins_neither_and_goes_the_same_way_in_any_order()
    {
        FoundationPiece[] pieces =
        [
            Ramp(), Ramp(y: 800), Ramp(x: -800, y: 500, foot: 400), Ramp(x: -1600, y: 500, foot: 800),
            Foundation(x: 800, y: -10), Foundation(x: 800, y: 810),
        ];

        Assert.Equal([0, 1, 1, 1, 0, 1], SlabsOf(pieces));
        Assert.Equal([1, 0, 1, 1, 1, 0], SlabsOf([.. pieces.Reverse()]));
    }

    [Fact]
    public void Ramps_side_by_side_are_no_row()
    {
        Assert.Equal([0, null, 0], SlabsOf([Ramp(), Ramp(y: 800), Foundation(x: 800)]));
    }

    [Fact]
    public void A_corner_ramp_down_to_two_sides_has_its_foot_at_either()
    {
        FoundationPiece corner = Ramp() with { Slope = FoundationSlope.DownToTwoSides };

        Assert.Equal([0, 0], SlabsOf([corner, Foundation(x: 800)]));
        Assert.Equal([0, 0], SlabsOf([corner, Foundation(y: -800)]));
        Assert.Equal([null, 0], SlabsOf([corner, Foundation(x: -800)]));
    }

    [Fact]
    public void A_corner_ramp_down_to_one_corner_has_its_foot_there()
    {
        FoundationPiece corner = Ramp() with { Slope = FoundationSlope.DownToOneCorner };

        Assert.Equal([0, 0], SlabsOf([corner, Foundation(x: -800, y: -800)]));
        Assert.Equal([null, 0], SlabsOf([corner, Foundation(x: 800, y: 800)]));
    }

    [Fact]
    public void A_tilted_foundation_goes_with_the_slab_at_its_lowest_edge()
    {
        const double degrees = 30;
        (double sin, double cos) = Math.SinCos(degrees * Math.PI / 180);
        FoundationPiece tilted = Foundation(x: 400 + (400 * cos) + (200 * sin), top: 200 + (400 * sin) - (200 * cos)).TiltedSideways(-degrees);

        Assert.Equal([0, 0], SlabsOf([tilted, Foundation()]));
        Assert.Equal([null, 0], SlabsOf([tilted, Foundation(top: 200)]));
    }
}
