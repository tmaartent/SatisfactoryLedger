using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.Domain.Tests.Rails;

internal sealed class RailLayoutBuilder
{
    private readonly List<Track> tracks = [];

    private readonly List<TrackJoin> joins = [];

    private double nextX;

    public RailLayoutBuilder Track(string id, double metres = 100)
    {
        PointInMetres from = new(nextX, 0, 0);
        PointInMetres to = new(nextX + metres, 0, 0);
        PointInMetres along = new(metres, 0, 0);
        nextX += metres;
        return Track(id, new CurvePoint(from, along, along), new CurvePoint(to, along, along));
    }

    public RailLayoutBuilder Track(string id, params CurvePoint[] curve)
    {
        tracks.Add(new Track(BuildableId.Of(id), curve));
        return this;
    }

    public RailLayoutBuilder Join(string track, int end, string other, int otherEnd)
    {
        joins.Add(new TrackJoin(new TrackEnd(BuildableId.Of(track), end), new TrackEnd(BuildableId.Of(other), otherEnd)));
        return this;
    }

    public RailLayoutBuilder Line(params string[] ids)
    {
        foreach ((string from, string to) in ids.Zip(ids.Skip(1)))
        {
            Join(from, 1, to, 0);
        }

        return this;
    }

    public RailLayout Build() => new(tracks, joins);
}
