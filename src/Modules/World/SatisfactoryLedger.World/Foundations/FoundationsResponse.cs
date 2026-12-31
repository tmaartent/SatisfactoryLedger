namespace SatisfactoryLedger.World.Foundations;

internal sealed record FoundationsResponse(
    FoundationsStatus Status,
    IReadOnlyList<FoundationShapeResponse> Shapes,
    IReadOnlyList<FoundationRotationResponse> Rotations,
    IReadOnlyList<FoundationPieceResponse> Pieces,
    IReadOnlyList<double> SlabTops)
{
    private const int DecimalsOfACentimetre = 1;

    private const int DecimalsOfARotation = 5;

    public static FoundationsResponse For(FoundationsDocument? foundations) => foundations switch
    {
        null => Without(FoundationsStatus.OlderSnapshot),
        { UnknownToTheCatalog: true } => Without(FoundationsStatus.UnknownToTheCatalog),
        _ => Holding(foundations),
    };

    private static FoundationsResponse Without(FoundationsStatus status) => new(status, [], [], [], []);

    private static FoundationsResponse Holding(FoundationsDocument foundations)
    {
        var shapes = new NumberedOnce<FoundationShapeResponse>();
        var rotations = new NumberedOnce<FoundationRotationResponse>();
        List<FoundationPieceResponse> pieces = [];
        (IEnumerable<(FoundationClassDocument, IEnumerable<(FoundationPieceDocument Piece, int? Slab)>)> classes, IReadOnlyList<double> slabTops) = foundations.WithSlabs();
        foreach ((FoundationClassDocument ofClass, IEnumerable<(FoundationPieceDocument Piece, int? Slab)> withSlabs) in classes)
        {
            int shape = shapes.NumberOf(new FoundationShapeResponse(ofClass.Shape, ofClass.SizeX, ofClass.SizeY, ofClass.Height, ofClass.Rise));
            pieces.AddRange(withSlabs.Select(placed => new FoundationPieceResponse(
                shape,
                Rounded(placed.Piece.X, DecimalsOfACentimetre),
                Rounded(placed.Piece.Y, DecimalsOfACentimetre),
                Rounded(placed.Piece.Z, DecimalsOfACentimetre),
                rotations.NumberOf(RotationOf(placed.Piece)),
                placed.Slab)));
        }

        return new FoundationsResponse(FoundationsStatus.Held, shapes.Values, rotations.Values, pieces, [.. slabTops.Select(HeightOf)]);
    }

    public static double HeightOf(double top) => Rounded(top, DecimalsOfACentimetre);

    private static FoundationRotationResponse RotationOf(FoundationPieceDocument piece) => new(
        Rounded(piece.Qx, DecimalsOfARotation),
        Rounded(piece.Qy, DecimalsOfARotation),
        Rounded(piece.Qz, DecimalsOfARotation),
        Rounded(piece.Qw, DecimalsOfARotation));

    private static double Rounded(double value, int decimals) => Math.Round(value, decimals) is var rounded and not 0 ? rounded : 0;
}
