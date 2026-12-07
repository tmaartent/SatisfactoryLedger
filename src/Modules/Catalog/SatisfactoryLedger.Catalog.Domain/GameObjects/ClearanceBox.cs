namespace SatisfactoryLedger.Catalog.Domain.GameObjects;

public sealed record ClearanceBox(decimal MinX, decimal MinY, decimal MaxX, decimal MaxY, bool Soft)
{
    public ClearanceVolume? Volume { get; init; }
}