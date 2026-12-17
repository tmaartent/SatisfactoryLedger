namespace SatisfactoryLedger.World.Domain.Rails;

public sealed record Platform(BuildableId Id, PlatformKind Kind, BuildableId Track, PointInMetres Facing)
{
    public string? ClassName { get; init; }
}
