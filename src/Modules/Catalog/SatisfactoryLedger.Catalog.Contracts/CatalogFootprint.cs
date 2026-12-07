namespace SatisfactoryLedger.Catalog.Contracts;

public sealed record CatalogFootprint(string Id, decimal MinX, decimal MinY, decimal MaxX, decimal MaxY, IReadOnlyList<CatalogVolume> Volumes);