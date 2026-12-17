namespace SatisfactoryLedger.World.Domain.Rails;

public sealed record TrainStation(BuildableId Id, string Name, BuildableId Track, PointInMetres Facing, IReadOnlyList<Platform> Platforms)
{
    public BuildableId? Identifier { get; init; }

    public string? ClassName { get; init; }

    public IReadOnlyList<BuildableId> Tracks => [Track, .. Platforms.Select(platform => platform.Track)];

    public bool IsTurnedRound(Platform platform) => Facing.Dot(platform.Facing) < 0;
}
