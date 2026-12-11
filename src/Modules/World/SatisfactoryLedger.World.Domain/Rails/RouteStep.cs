namespace SatisfactoryLedger.World.Domain.Rails;

internal sealed record RouteStep(Track Track, TrackEnd Entered)
{
    public TrackEnd Left => Entered.Opposite;

    public RouteStretch Stretch(double from, double to) => Entered.Index == 0
        ? new RouteStretch(Track.Id, from, to)
        : new RouteStretch(Track.Id, Track.LengthMetres - to, Track.LengthMetres - from);
}
