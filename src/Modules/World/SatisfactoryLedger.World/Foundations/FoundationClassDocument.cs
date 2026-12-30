using SatisfactoryLedger.Catalog.Contracts;
using SatisfactoryLedger.World.Domain.Foundations;

namespace SatisfactoryLedger.World.Foundations;

internal sealed record FoundationClassDocument(
    string ClassName,
    CatalogFoundationShape Shape,
    CatalogFoundationTop Top,
    CatalogFoundationSlope Slope,
    decimal SizeX,
    decimal SizeY,
    decimal Height,
    decimal Rise,
    IReadOnlyList<FoundationPieceDocument> Pieces)
{
    public static FoundationClassDocument From(CatalogFoundation foundation, IEnumerable<FoundationPieceDocument> pieces) => new(
        foundation.Id, foundation.Shape, foundation.Top, foundation.Slope, foundation.SizeX, foundation.SizeY, foundation.Height, foundation.Rise, [.. pieces]);

    public IEnumerable<FoundationPiece> ToDomain()
    {
        var top = Enum.Parse<FoundationTop>(Top.ToString());
        var slope = Enum.Parse<FoundationSlope>(Slope.ToString());
        return Pieces.Select(piece => new FoundationPiece(
            top, slope, (double)SizeX, (double)SizeY, (double)Height, piece.X, piece.Y, piece.Z, new Rotation(piece.Qx, piece.Qy, piece.Qz, piece.Qw)));
    }
}
