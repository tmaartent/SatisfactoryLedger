namespace SatisfactoryLedger.World.Domain.Rails;

public sealed record TrackEnd(BuildableId Track, int Index)
{
    public TrackEnd Opposite => this with { Index = 1 - Index };

    public static IReadOnlyList<TrackEnd> BothOf(BuildableId track) => [new(track, 0), new(track, 1)];
}
