using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.Domain.Tests.Rails;

internal sealed class RailLayoutBuilder
{
    private readonly List<Track> tracks = [];

    private readonly List<TrackJoin> joins = [];

    private readonly List<Signal> signals = [];

    private readonly List<TrainStation> stations = [];

    private readonly List<BufferStop> bufferStops = [];

    private readonly List<Train> trains = [];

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

    public RailLayoutBuilder Signal(string id, SignalKind kind, string guarded, string observed, bool twoWay = false)
    {
        TrackJoin join = joins.Single(join => (join.A.Track.Id, join.B.Track.Id) == (guarded, observed) || (join.A.Track.Id, join.B.Track.Id) == (observed, guarded));
        TrackEnd EndOf(string track) => join.A.Track.Id == track ? join.A : join.B;
        signals.Add(new Signal(BuildableId.Of(id), kind, [EndOf(guarded)], [EndOf(observed)], twoWay));
        return this;
    }

    public RailLayoutBuilder Signal(string id, SignalKind kind, TrackEnd[] guarded, TrackEnd[] observed, PointInMetres? standsAt = null)
    {
        signals.Add(new Signal(BuildableId.Of(id), kind, guarded, observed, IsTwoWay: false) { StandsAt = standsAt });
        return this;
    }

    public RailLayoutBuilder Station(string name, string track, params (string Id, PlatformKind Kind, string Track)[] platforms)
    {
        PointInMetres dockedTravellingEast = new(-1, 0, 0);
        stations.Add(new TrainStation(
            BuildableId.Of(name),
            name,
            BuildableId.Of(track),
            dockedTravellingEast,
            [.. platforms.Select(platform => new Platform(BuildableId.Of(platform.Id), platform.Kind, BuildableId.Of(platform.Track), dockedTravellingEast))])
        {
            Identifier = IdentifierOf(name),
        });
        return this;
    }

    public RailLayoutBuilder BufferStop(string id, string track, int end)
    {
        bufferStops.Add(new BufferStop(BuildableId.Of(id), new TrackEnd(BuildableId.Of(track), end)));
        return this;
    }

    public RailLayoutBuilder Train(string name, string vehicles, params string[] stops)
    {
        trains.Add(new Train(
            BuildableId.Of(name),
            name,
            [.. vehicles.Split(' ').Select((vehicle, place) => new Vehicle(BuildableId.Of($"{name} {place}"), vehicle.Contains('L') ? VehicleKind.Locomotive : VehicleKind.FreightWagon, vehicle.StartsWith('<')))],
            [.. stops.Select(IdentifierOf)]));
        return this;
    }

    public RailLayout Build() => new(tracks, joins, signals, stations, bufferStops, trains);

    private static BuildableId IdentifierOf(string station) => BuildableId.Of(station + " identifier");
}
