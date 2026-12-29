namespace SatisfactoryLedger.World.Foundations;

internal sealed record FoundationsResponse(
    FoundationsStatus Status,
    IReadOnlyList<FoundationShapeResponse> Shapes,
    IReadOnlyList<FoundationRotationResponse> Rotations,
    IReadOnlyList<FoundationPieceResponse> Pieces)
{
    private const int DecimalsOfACentimetre = 1;

    private const int DecimalsOfARotation = 5;

    public static FoundationsResponse For(FoundationsDocument? foundations) => foundations switch
    {
        null => Without(FoundationsStatus.OlderSnapshot),
        { UnknownToTheCatalog: true } => Without(FoundationsStatus.UnknownToTheCatalog),
        _ => Holding(foundations),
    };

    private static FoundationsResponse Without(FoundationsStatus status) => new(status, [], [], []);

    private static FoundationsResponse Holding(FoundationsDocument foundations)
    {
        IReadOnlyList<int?> slabs = foundations.SlabOfEachPiece();
        var shapes = new NumberedOnce<FoundationShapeResponse>();
        var rotations = new NumberedOnce<FoundationRotationResponse>();
        List<FoundationPieceResponse> pieces = [];
        foreach (FoundationClassDocument ofClass in foundations.Classes)
        {
            int shape = shapes.NumberOf(new FoundationShapeResponse(ofClass.Shape, ofClass.SizeX, ofClass.SizeY, ofClass.Height, ofClass.Rise));
            int before = pieces.Count;
            pieces.AddRange(ofClass.Pieces.Select((piece, inClass) => new FoundationPieceResponse(
                shape,
                Rounded(piece.X, DecimalsOfACentimetre),
                Rounded(piece.Y, DecimalsOfACentimetre),
                Rounded(piece.Z, DecimalsOfACentimetre),
                rotations.NumberOf(RotationOf(piece)),
                slabs[before + inClass])));
        }

        return new FoundationsResponse(FoundationsStatus.Held, shapes.Values, rotations.Values, pieces);
    }

    private static FoundationRotationResponse RotationOf(FoundationPieceDocument piece) => new(
        Rounded(piece.Qx, DecimalsOfARotation),
        Rounded(piece.Qy, DecimalsOfARotation),
        Rounded(piece.Qz, DecimalsOfARotation),
        Rounded(piece.Qw, DecimalsOfARotation));

    private static double Rounded(double value, int decimals) => Math.Round(value, decimals) is var rounded and not 0 ? rounded : 0;
}
