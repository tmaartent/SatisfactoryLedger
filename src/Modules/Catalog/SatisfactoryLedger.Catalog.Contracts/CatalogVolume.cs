namespace SatisfactoryLedger.Catalog.Contracts;

public sealed record CatalogVolume(
    decimal MinX,
    decimal MinY,
    decimal MinZ,
    decimal MaxX,
    decimal MaxY,
    decimal MaxZ,
    decimal RotationX,
    decimal RotationY,
    decimal RotationZ,
    decimal RotationW,
    decimal OffsetX,
    decimal OffsetY,
    decimal OffsetZ);
