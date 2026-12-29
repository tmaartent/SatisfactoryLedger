using SatisfactoryLedger.Catalog.Contracts;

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
}
