using SatisfactoryLedger.Catalog.Contracts;

namespace SatisfactoryLedger.World.Foundations;

internal sealed record FoundationShapeResponse(CatalogFoundationShape Shape, decimal SizeX, decimal SizeY, decimal Height, decimal Rise);
