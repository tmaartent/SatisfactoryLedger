using SatisfactoryLedger.Catalog.Domain.GameObjects;

namespace SatisfactoryLedger.Catalog.Domain.Tests.GameObjects;

public class FoundationTests
{
    private static Foundation Of(FoundationShape shape, decimal height = 400) =>
        Foundation.Create(FoundationId.Of("Build_Foundation_8x4_01_C"), shape, sizeX: 800, sizeY: 800, height);

    [Theory]
    [InlineData(FoundationShape.Flat, FoundationTop.Flat)]
    [InlineData(FoundationShape.InnerCornerExtension, FoundationTop.Flat)]
    [InlineData(FoundationShape.OuterCornerExtension, FoundationTop.Flat)]
    [InlineData(FoundationShape.InvertedRamp, FoundationTop.Flat)]
    [InlineData(FoundationShape.InvertedUpCornerRamp, FoundationTop.Flat)]
    [InlineData(FoundationShape.InvertedDownCornerRamp, FoundationTop.Flat)]
    [InlineData(FoundationShape.Ramp, FoundationTop.Sloped)]
    [InlineData(FoundationShape.DoubleRamp, FoundationTop.Sloped)]
    [InlineData(FoundationShape.UpCornerRamp, FoundationTop.Sloped)]
    [InlineData(FoundationShape.DownCornerRamp, FoundationTop.Sloped)]
    [InlineData(FoundationShape.Stairs, FoundationTop.Sloped)]
    [InlineData(FoundationShape.QuarterPipe, FoundationTop.Neither)]
    [InlineData(FoundationShape.InnerCornerQuarterPipe, FoundationTop.Neither)]
    [InlineData(FoundationShape.OuterCornerQuarterPipe, FoundationTop.Neither)]
    [InlineData(FoundationShape.InvertedQuarterPipe, FoundationTop.Neither)]
    [InlineData(FoundationShape.InvertedInnerCornerQuarterPipe, FoundationTop.Neither)]
    [InlineData(FoundationShape.InvertedOuterCornerQuarterPipe, FoundationTop.Neither)]
    public void A_shape_has_a_flat_top_a_slope_or_neither(FoundationShape shape, FoundationTop top)
    {
        Assert.Equal(top, Of(shape).Top);
    }

    [Theory]
    [InlineData(FoundationShape.Ramp, FoundationSlope.DownTowardsX)]
    [InlineData(FoundationShape.DoubleRamp, FoundationSlope.DownTowardsX)]
    [InlineData(FoundationShape.Stairs, FoundationSlope.DownTowardsX)]
    [InlineData(FoundationShape.UpCornerRamp, FoundationSlope.DownToTwoSides)]
    [InlineData(FoundationShape.DownCornerRamp, FoundationSlope.DownToOneCorner)]
    [InlineData(FoundationShape.InvertedRamp, FoundationSlope.DownTowardsX)]
    [InlineData(FoundationShape.InvertedUpCornerRamp, FoundationSlope.DownToOneCorner)]
    [InlineData(FoundationShape.InvertedDownCornerRamp, FoundationSlope.DownToTwoSides)]
    [InlineData(FoundationShape.Flat, FoundationSlope.None)]
    [InlineData(FoundationShape.OuterCornerExtension, FoundationSlope.None)]
    [InlineData(FoundationShape.QuarterPipe, FoundationSlope.None)]
    public void A_ramp_upright_or_inverted_slopes_down_the_way_its_shape_faces(FoundationShape shape, FoundationSlope slope)
    {
        Assert.Equal(slope, Of(shape).Slope);
    }

    [Theory]
    [InlineData(FoundationShape.Ramp, 400)]
    [InlineData(FoundationShape.InvertedRamp, 400)]
    [InlineData(FoundationShape.UpCornerRamp, 400)]
    [InlineData(FoundationShape.QuarterPipe, 400)]
    [InlineData(FoundationShape.Flat, 0)]
    [InlineData(FoundationShape.OuterCornerExtension, 0)]
    public void A_slope_rises_over_the_whole_height_and_a_flat_foundation_has_no_rise(FoundationShape shape, int rise)
    {
        Assert.Equal(rise, Of(shape).Rise);
    }

    [Fact]
    public void A_foundation_has_some_thickness()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Of(FoundationShape.Flat, height: 0));
    }

    [Fact]
    public void A_foundation_from_a_newer_game_file_takes_its_shape_and_size()
    {
        Foundation stored = Of(FoundationShape.Flat);
        stored.MarkNoLongerInGame();

        stored.UpdateFromGame(Of(FoundationShape.Ramp, height: 200));

        Assert.Equal((FoundationShape.Ramp, 200m, true), (stored.Shape, stored.Height, stored.IsInGame));
    }
}
