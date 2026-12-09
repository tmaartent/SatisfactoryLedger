namespace SatisfactoryLedger.World.Domain.Rails;

public sealed record TrainStation(BuildableId Id, string Name, BuildableId Track, PointInMetres Facing, IReadOnlyList<Platform> Platforms)
{
    public BuildableId? Identifier { get; init; }

    public bool IsTurnedRound(Platform platform) =>
        (Facing.X * platform.Facing.X) + (Facing.Y * platform.Facing.Y) + (Facing.Z * platform.Facing.Z) < 0;
}
