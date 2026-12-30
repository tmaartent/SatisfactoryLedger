using SatisfactoryLedger.World.Domain.Foundations;

using static SatisfactoryLedger.World.Domain.Tests.Foundations.Pieces;

namespace SatisfactoryLedger.World.Domain.Tests.Foundations;

[Trait("Rule", "BR-W15")]
public class SlabsTests
{
    private const int SeedOfTheShuffle = 546;

    private static void AssertOneSlab(params FoundationPiece[] pieces) => Assert.Equal(pieces.Select(_ => (int?)0), SlabsOf(pieces));

    private static void AssertTwoSlabs(FoundationPiece one, FoundationPiece other) => Assert.Equal([0, 1], SlabsOf([one, other]).Order());

    private static IEnumerable<double> TopsOf(FoundationPiece[] pieces) => Slabs.Of(pieces).ByNumber.Select(slab => slab.Top);

    [Fact]
    public void A_world_without_foundations_has_no_slab()
    {
        Assert.Empty(SlabsOf([]));
    }

    [Fact]
    public void Foundations_side_by_side_are_one_slab()
    {
        AssertOneSlab(Foundation(), Foundation(x: 800), Foundation(x: 1600));
    }

    [Fact]
    public void Foundations_of_unlike_thickness_with_level_tops_are_one_slab()
    {
        AssertOneSlab(Foundation(thickness: 400), Foundation(x: 800, thickness: 100));
    }

    [Fact]
    public void Tops_5_cm_apart_in_height_are_one_slab()
    {
        AssertOneSlab(Foundation(), Foundation(x: 800, top: 5));
    }

    [Fact]
    public void Tops_more_than_5_cm_apart_in_height_are_two_slabs()
    {
        AssertTwoSlabs(Foundation(), Foundation(x: 800, top: 5.1));
    }

    [Fact]
    public void A_gap_of_5_cm_does_not_split_a_slab()
    {
        AssertOneSlab(Foundation(), Foundation(x: 805));
    }

    [Fact]
    public void A_wider_gap_splits_a_slab()
    {
        AssertTwoSlabs(Foundation(), Foundation(x: 805.1));
    }

    [Theory]
    [InlineData(10)]
    [InlineData(37)]
    [InlineData(90)]
    [InlineData(200)]
    public void Foundations_share_an_edge_at_any_angle_to_the_world(double degrees)
    {
        AssertOneSlab(Foundation().InAWorldTurned(degrees), Foundation(x: 800, y: 400).InAWorldTurned(degrees));
    }

    [Theory]
    [InlineData(10)]
    [InlineData(37)]
    public void A_gap_splits_a_slab_at_any_angle_to_the_world(double degrees)
    {
        AssertTwoSlabs(Foundation().InAWorldTurned(degrees), Foundation(x: 806).InAWorldTurned(degrees));
    }

    [Fact]
    public void Foundations_that_meet_at_a_corner_only_are_two_slabs()
    {
        AssertTwoSlabs(Foundation(), Foundation(x: 800, y: 800));
    }

    [Fact]
    public void A_foundation_that_points_a_corner_at_the_edge_of_another_is_another_slab()
    {
        AssertTwoSlabs(Foundation(), Foundation(x: 400 + (400 * Math.Sqrt(2))).Turned(45));
    }

    [Fact]
    public void An_edge_is_shared_from_30_cm()
    {
        AssertOneSlab(Foundation(), Foundation(x: 800, y: 774));
        AssertTwoSlabs(Foundation(), Foundation(x: 800, y: 776));
    }

    [Fact]
    public void Foundations_turned_a_little_that_overlap_are_one_slab()
    {
        AssertOneSlab(Foundation(), Foundation(x: 750).Turned(10));
    }

    [Fact]
    public void Foundations_at_the_same_place_are_one_slab()
    {
        AssertOneSlab(Foundation(), Foundation());
    }

    [Fact]
    public void A_hole_changes_nothing()
    {
        AssertOneSlab(
            Foundation(0, 0), Foundation(800, 0), Foundation(1600, 0),
            Foundation(0, 800), Foundation(1600, 800),
            Foundation(0, 1600), Foundation(800, 1600), Foundation(1600, 1600));
    }

    [Fact]
    public void A_foundation_directly_on_another_is_another_slab()
    {
        AssertTwoSlabs(Foundation(), Foundation(top: 400));
    }

    [Fact]
    public void Small_pieces_and_inverted_ramps_are_part_of_a_slab()
    {
        AssertOneSlab(
            Foundation(),
            Foundation(x: 600) with { SizeX = 400 },
            Foundation(x: -600, y: 200) with { SizeX = 400, SizeY = 400 },
            InvertedRamp(y: 800),
            InvertedRamp(y: -800) with { Slope = FoundationSlope.DownToOneCorner });
    }

    [Fact]
    public void A_quarter_pipe_has_no_slab_and_joins_none()
    {
        Assert.Equal([0, null, 1], SlabsOf([Foundation(), QuarterPipe(x: 800), Foundation(x: 1600)]));
    }

    [Fact]
    public void A_foundation_5_cm_out_of_level_is_level()
    {
        AssertOneSlab(Foundation(), Foundation(x: 800).TiltedSideways(DegreesFor(4.9)));
    }

    [Fact]
    public void A_foundation_more_out_of_level_makes_no_slab()
    {
        Assert.Equal([null], SlabsOf([Foundation().TiltedSideways(DegreesFor(5.1))]));
    }

    [Fact]
    public void A_foundation_upside_down_is_part_of_a_slab()
    {
        AssertOneSlab(Foundation(), Foundation(x: 800).UpsideDown());
    }

    [Fact]
    public void A_ramp_upside_down_shows_its_flat_side_and_an_inverted_ramp_its_slope()
    {
        AssertOneSlab(Foundation(), Ramp(x: 800, foot: -400).UpsideDown());
        Assert.Equal([null], SlabsOf([InvertedRamp().UpsideDown()]));
    }

    [Fact]
    public void Slabs_are_numbered_from_the_lowest_up()
    {
        Assert.Equal([2, 0, 1], SlabsOf([Foundation(top: 800), Foundation(), Foundation(top: 400)]));
    }

    [Fact]
    public void A_slab_is_as_high_as_its_lowest_level_top_whatever_ramp_goes_with_it()
    {
        Assert.Equal([0, 400], TopsOf([Foundation(top: 400), Foundation(x: 5000), Foundation(x: 5800, top: 4), Ramp(x: 4200), Ramp(x: 800)]));
    }

    [Fact]
    public void A_foundation_upside_down_or_up_to_5_cm_out_of_level_counts_for_the_height_of_its_slab()
    {
        Assert.Equal([400], TopsOf([Foundation(top: 400).UpsideDown()]));
        Assert.Equal([400], TopsOf([Foundation(top: 400).TiltedSideways(DegreesFor(4.9))]).Select(top => Math.Round(top)));
    }

    [Fact]
    public void The_same_pieces_give_the_same_numbers_whatever_their_order()
    {
        List<FoundationPiece> pieces =
        [
            Foundation(), Foundation(), Foundation(x: 800), Foundation(x: 5000), Foundation(top: 400), Foundation(top: 400, thickness: 100),
            Ramp(x: -800), Ramp(x: -1600, foot: 400), Ramp(x: 9000), QuarterPipe(y: 800),
        ];
        Dictionary<FoundationPiece, int?> slabOf = pieces.Zip(SlabsOf(pieces)).DistinctBy(pair => pair.First).ToDictionary(pair => pair.First, pair => pair.Second);
        FoundationPiece[] shuffled = [.. pieces];
        new Random(SeedOfTheShuffle).Shuffle(shuffled);

        Assert.Equal(shuffled.Select(piece => slabOf[piece]), SlabsOf(shuffled));
    }

    private static double DegreesFor(double centimetresOutOfLevel) => Math.Asin(centimetresOutOfLevel / 800) * 180 / Math.PI;
}
