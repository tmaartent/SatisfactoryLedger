namespace SatisfactoryLedger.World.Snapshots;

internal sealed record VolumeDocument(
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
