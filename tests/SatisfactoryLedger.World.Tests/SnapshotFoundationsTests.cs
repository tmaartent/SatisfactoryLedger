using SatisfactoryLedger.Catalog.Contracts;
using SatisfactoryLedger.World.Foundations;
using SatisfactoryLedger.World.SaveFile;

namespace SatisfactoryLedger.World.Tests;

public class SnapshotFoundationsTests
{
    private static readonly CatalogFoundation Foundation = Known("Build_Foundation_8x4_01_C", CatalogFoundationShape.Flat);
    private static readonly CatalogFoundation AsphaltFoundation = Known("Build_Foundation_Asphalt_8x4_C", CatalogFoundationShape.Flat);
    private static readonly CatalogFoundation Ramp = Known("Build_Ramp_8x4_01_C", CatalogFoundationShape.Ramp);
    private static readonly SavedRotation Level = new(0, 0, 0, 1);

    [Fact]
    public void Walls_pillars_and_beams_are_no_foundations()
    {
        FoundationsResponse answer = AnswerFor(
            [Piece("Build_Wall_8x4_01_C"), Piece(Foundation.Id), Piece("Build_PillarMiddle_C"), Piece("Build_Beam_C")], Foundation);

        Assert.Equal(FoundationsStatus.Held, answer.Status);
        Assert.Single(answer.Pieces);
    }

    [Fact]
    public void A_world_with_walls_alone_holds_an_empty_list()
    {
        FoundationsResponse answer = AnswerFor([Piece("Build_Wall_8x4_01_C")]);

        Assert.Equal(FoundationsStatus.Held, answer.Status);
        Assert.Empty(answer.Pieces);
    }

    [Fact]
    public void A_world_without_any_such_piece_holds_an_empty_list_whatever_the_catalog_knows()
    {
        Assert.Equal(FoundationsStatus.Held, AnswerFrom(FoundationsDocument.Create([], new CatalogFoundations(KnowsAny: false, []))).Status);
    }

    [Fact]
    public void Foundations_of_one_shape_in_two_materials_share_it()
    {
        FoundationsResponse answer = AnswerFor([Piece(Foundation.Id), Piece(AsphaltFoundation.Id), Piece(Ramp.Id)], Foundation, AsphaltFoundation, Ramp);

        Assert.Equal(
            [new FoundationShapeResponse(CatalogFoundationShape.Flat, 800, 800, 400, 0), new FoundationShapeResponse(CatalogFoundationShape.Ramp, 800, 800, 400, 400)],
            answer.Shapes);
        Assert.Equal([0, 0, 1], answer.Pieces.Select(piece => piece.Shape));
    }

    [Fact]
    public void A_tilted_foundation_keeps_its_whole_rotation_and_pieces_turned_alike_share_it()
    {
        var tilted = new SavedRotation(0.123456, -0.2, 0.3, 0.9246789);

        FoundationsResponse answer = AnswerFor([Piece(Foundation.Id, tilted), Piece(Foundation.Id), Piece(Foundation.Id, tilted)], Foundation);

        Assert.Equal([new FoundationRotationResponse(0.12346, -0.2, 0.3, 0.92468), new FoundationRotationResponse(0, 0, 0, 1)], answer.Rotations);
        Assert.Equal([0, 1, 0], answer.Pieces.Select(piece => piece.Rotation));
    }

    [Trait("Rule", "BR-W15")]
    [Theory]
    [InlineData(CatalogFoundationSlope.DownTowardsX, 800, 0)]
    [InlineData(CatalogFoundationSlope.DownToTwoSides, 0, -800)]
    [InlineData(CatalogFoundationSlope.DownToOneCorner, -800, -800)]
    public void A_ramp_has_the_slab_at_the_foot_of_its_slope(CatalogFoundationSlope slope, double footX, double footY)
    {
        CatalogFoundation ramp = Ramp with { Slope = slope };
        SavedLightweightPiece slab = Piece(Foundation.Id) with { Position = new SavedPosition(footX, footY, -400) };

        Assert.Equal([0, 0], AnswerFor([Piece(ramp.Id), slab], ramp, Foundation).Pieces.Select(piece => piece.Slab));
    }

    [Trait("Rule", "BR-W15")]
    [Fact]
    public void The_answer_tells_how_high_each_slab_is_by_its_number()
    {
        SavedLightweightPiece above = Piece(Foundation.Id) with { Position = new SavedPosition(0, 0, 1000.04) };

        Assert.Equal([200, 1200], AnswerFor([above, Piece(Foundation.Id)], Foundation).SlabTops);
    }

    [Trait("Rule", "BR-W15")]
    [Fact]
    public void A_quarter_pipe_is_answered_without_a_slab()
    {
        var pipe = new CatalogFoundation(
            "Build_QuarterPipe_C", CatalogFoundationShape.QuarterPipe, CatalogFoundationTop.Neither, CatalogFoundationSlope.None, 800, 800, 400, Rise: 400);

        Assert.Null(Assert.Single(AnswerFor([Piece(pipe.Id)], pipe).Pieces).Slab);
    }

    [Fact]
    public void A_place_is_told_to_a_millimetre()
    {
        SavedLightweightPiece piece = Piece(Foundation.Id) with { Position = new SavedPosition(1234.5678, -0.04, 100) };

        FoundationPieceResponse answered = Assert.Single(AnswerFor([piece], Foundation).Pieces);

        Assert.Equal((1234.6, 0, 100), (answered.X, answered.Y, answered.Z));
    }

    [Fact]
    public void A_snapshot_keeps_its_pieces_unrounded()
    {
        SavedLightweightPiece piece = Piece(Foundation.Id, new SavedRotation(0.123456789, 0, 0, 0.99235)) with { Position = new SavedPosition(1234.56789, 2, 3) };

        FoundationsDocument stored = Stored(FoundationsDocument.Create([piece], new CatalogFoundations(KnowsAny: true, [Foundation])));

        Assert.Equal(new FoundationPieceDocument(1234.56789, 2, 3, 0.123456789, 0, 0, 0.99235), Assert.Single(Assert.Single(stored.Classes).Pieces));
    }

    private static CatalogFoundation Known(string id, CatalogFoundationShape shape) =>
        shape == CatalogFoundationShape.Flat
            ? new(id, shape, CatalogFoundationTop.Flat, CatalogFoundationSlope.None, 800, 800, 400, Rise: 0)
            : new(id, shape, CatalogFoundationTop.Sloped, CatalogFoundationSlope.DownTowardsX, 800, 800, 400, Rise: 400);

    private static SavedLightweightPiece Piece(string className, SavedRotation? rotation = null) =>
        new(className, new SavedPosition(0, 0, 0), rotation ?? Level);

    private static FoundationsResponse AnswerFor(SavedLightweightPiece[] pieces, params CatalogFoundation[] known) =>
        AnswerFrom(FoundationsDocument.Create(pieces, new CatalogFoundations(KnowsAny: true, known)));

    private static FoundationsResponse AnswerFrom(FoundationsDocument foundations) => FoundationsResponse.For(Stored(foundations));

    private static FoundationsDocument Stored(FoundationsDocument foundations) => FoundationsDocument.FromJson(foundations.ToJson());
}
