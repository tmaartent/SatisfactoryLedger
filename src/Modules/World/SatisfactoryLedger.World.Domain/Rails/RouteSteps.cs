namespace SatisfactoryLedger.World.Domain.Rails;

internal sealed class RouteSteps
{
    private readonly RailLayout layout;

    private readonly Dictionary<(TrackEnd Leaving, TrackEnd Entering), Signal> passedForwards;

    public RouteSteps(RailLayout layout)
    {
        this.layout = layout;
        passedForwards = Signalling.OnTrack(layout)
            .SelectMany(signal => signal.Guarded.SelectMany(guarded => signal.Observed.Select(observed => (Key: (guarded, observed), Signal: signal))))
            .GroupBy(entry => entry.Key)
            .ToDictionary(group => group.Key, group => group.First().Signal);
    }

    public IReadOnlyList<RouteStep> Along(Leg leg)
    {
        List<RouteStep> steps = [];
        for (int i = 0; i < leg.Tracks.Count; i++)
        {
            Track track = leg.Tracks[i];
            steps.Add(new RouteStep(track, i == 0 ? FirstEntered(leg) : EnteredAfter(steps[^1], track)));
        }

        return steps;
    }

    public Room? RoomAfter(IReadOnlyList<RouteStep> steps, int step)
    {
        if (PassedInto(steps, step) is not { } signal)
        {
            return null;
        }

        int last = step;
        while (last + 1 < steps.Count && PassedInto(steps, last + 1) is null)
        {
            last++;
        }

        List<Track> tracks = [.. steps.Skip(step).Take(last - step + 1).Select(entered => entered.Track)];
        Block? ahead = last + 1 < steps.Count ? layout.BlockOf(steps[last + 1].Track) : null;
        return new Room(signal, signal.StandsAt ?? layout.PlaceOf(steps[step].Entered).At, tracks, tracks.Sum(track => track.LengthMetres), last, ahead);
    }

    public static TrainStanding StandingIn(Leg leg, IReadOnlyList<RouteStep> steps, Room room, Train train)
    {
        double length = train.LengthMetres;
        int firstOfRoom = room.LastStep - room.Tracks.Count + 1;
        return new TrainStanding(
            leg.From,
            leg.To,
            room.Signal,
            room.Place,
            room.Tracks,
            room.Metres,
            Back(steps, room.LastStep, Math.Min(length, room.Metres)),
            !train.FitsIn(room.Metres) ? Back(steps, firstOfRoom - 1, length - room.Metres) : [],
            train.FrontFirst,
            room.Ahead);
    }

    public static List<TrackSpan> Back(IReadOnlyList<RouteStep> steps, int step, double metres)
    {
        List<TrackSpan> spans = [];
        for (int k = step; k >= 0 && metres > 0; k--)
        {
            double until = steps[k].Track.LengthMetres;
            double taken = Math.Min(until, metres);
            spans.Add(steps[k].Span(until - taken, until));
            metres -= taken;
        }

        return spans;
    }

    private Signal? PassedInto(IReadOnlyList<RouteStep> steps, int step) =>
        step > 0 ? passedForwards.GetValueOrDefault((steps[step - 1].Left, steps[step].Entered)) : null;

    private TrackEnd FirstEntered(Leg leg)
    {
        TrackEnd entry = layout.EntryOf(leg.From);
        if (leg.Tracks.Count < 2)
        {
            return entry;
        }

        BuildableId next = leg.Tracks[1].Id;
        return layout.JoinedTo(entry.Opposite).Any(end => end.Track == next) ? entry : entry.Opposite;
    }

    private TrackEnd EnteredAfter(RouteStep before, Track track) =>
        layout.JoinedTo(before.Left).FirstOrDefault(end => end.Track == track.Id)
        ?? TrackEnd.BothOf(track.Id).First(end => layout.JoinedTo(end).Any(joined => joined.Track == before.Track.Id));
}
