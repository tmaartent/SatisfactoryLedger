using SatisfactoryLedger.Catalog.Contracts;
using SatisfactoryLedger.World.Domain.Foundations;

namespace SatisfactoryLedger.World.Foundations;

internal sealed record FoundationClassDocument(
    string ClassName,
    CatalogFoundationShape Shape,
    CatalogFoundationTop Top,
    decimal SizeX,
    decimal SizeY,
    decimal Height,
    decimal Rise,
    IReadOnlyList<FoundationPieceDocument> Pieces)
{
    public static FoundationClassDocument From(CatalogFoundation foundation, IEnumerable<FoundationPieceDocument> pieces) =>
        new(foundation.Id, foundation.Shape, foundation.Top, foundation.SizeX, foundation.SizeY, foundation.Height, foundation.Rise, [.. pieces]);

    public IEnumerable<FoundationPiece> ToDomain()
    {
        FoundationTop top = Top switch
        {
            CatalogFoundationTop.Flat => FoundationTop.Flat,
            CatalogFoundationTop.Sloped => FoundationTop.Sloped,
            _ => FoundationTop.Neither,
        };
        FoundationSlope slope = Shape switch
        {
            CatalogFoundationShape.Ramp or CatalogFoundationShape.DoubleRamp or CatalogFoundationShape.Stairs
                or CatalogFoundationShape.InvertedRamp => FoundationSlope.DownTowardsX,
            CatalogFoundationShape.UpCornerRamp or CatalogFoundationShape.InvertedDownCornerRamp => FoundationSlope.DownToTwoSides,
            CatalogFoundationShape.DownCornerRamp or CatalogFoundationShape.InvertedUpCornerRamp => FoundationSlope.DownToOneCorner,
            _ => FoundationSlope.None,
        };
        return Pieces.Select(piece => new FoundationPiece(
            top, slope, (double)SizeX, (double)SizeY, (double)Height, piece.X, piece.Y, piece.Z, new Rotation(piece.Qx, piece.Qy, piece.Qz, piece.Qw)));
    }
}
