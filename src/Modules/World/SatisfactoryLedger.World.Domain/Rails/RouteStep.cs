namespace SatisfactoryLedger.World.Domain.Rails;

internal sealed record RouteStep(Track Track, TrackEnd Entered)
{
    public TrackEnd Left => Entered.Opposite;

    public TrackSpan Span(double from, double to) => Entered.Index == 0
        ? new TrackSpan(Track.Id, from, to)
        : new TrackSpan(Track.Id, Track.LengthMetres - from, Track.LengthMetres - to);
}
