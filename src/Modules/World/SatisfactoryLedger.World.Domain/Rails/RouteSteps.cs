namespace SatisfactoryLedger.World.Domain.Rails;

internal sealed class RouteSteps
{
    private readonly Dictionary<(TrackEnd Leaving, TrackEnd Entering), Signal> passedForwards;

    public RouteSteps(RailLayout layout)
    {
        Layout = layout;
        passedForwards = Signalling.OnTrack(layout)
            .SelectMany(signal => signal.Guarded.SelectMany(guarded => signal.Observed.Select(observed => (Key: (guarded, observed), Signal: signal))))
            .GroupBy(entry => entry.Key)
            .ToDictionary(group => group.Key, group => group.First().Signal);
    }

    public RailLayout Layout { get; }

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

    public Signal? PassedInto(IReadOnlyList<RouteStep> steps, int step) =>
        step > 0 ? passedForwards.GetValueOrDefault((steps[step - 1].Left, steps[step].Entered)) : null;

    public int LastOfRoom(IReadOnlyList<RouteStep> steps, int step)
    {
        int last = step;
        while (last + 1 < steps.Count && PassedInto(steps, last + 1) is null)
        {
            last++;
        }

        return last;
    }

    public static List<RouteStretch> Back(IReadOnlyList<RouteStep> steps, int step, double at, double metres)
    {
        List<RouteStretch> stretches = [];
        for (int k = step; k >= 0 && metres > 0; k--)
        {
            double until = k == step ? at : steps[k].Track.LengthMetres;
            double taken = Math.Min(until, metres);
            stretches.Add(steps[k].Stretch(until - taken, until));
            metres -= taken;
        }

        return stretches;
    }

    private TrackEnd FirstEntered(Leg leg)
    {
        TrackEnd entry = Layout.EntryOf(leg.From);
        if (leg.Tracks.Count < 2)
        {
            return entry;
        }

        BuildableId next = leg.Tracks[1].Id;
        return Layout.JoinedTo(entry.Opposite).Any(end => end.Track == next) ? entry : entry.Opposite;
    }

    private TrackEnd EnteredAfter(RouteStep before, Track track) =>
        Layout.JoinedTo(before.Left).FirstOrDefault(end => end.Track == track.Id)
        ?? TrackEnd.BothOf(track.Id).First(end => Layout.JoinedTo(end).Any(joined => joined.Track == before.Track.Id));
}
