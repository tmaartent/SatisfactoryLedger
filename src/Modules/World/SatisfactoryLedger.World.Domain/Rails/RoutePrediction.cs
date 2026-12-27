namespace SatisfactoryLedger.World.Domain.Rails;

internal sealed class RoutePrediction(
    IReadOnlyDictionary<BuildableId, Track> byId,
    ILookup<TrackEnd, TrackEnd> joinedTo,
    IReadOnlySet<BuildableId> stationTracks,
    Func<TrainStation, TrackEnd> entryOf,
    Func<TrackEnd, TrackEnd, bool> mayPassWithSignals)
{
    private const double StationPenaltyMetres = 100;

    private const double TieMetres = 1;

    private const int MostStepsPerSearch = 100_000;

    public (IReadOnlyList<Track>? Tracks, LegProblem? Problem) Between(TrainStation from, TrainStation to, bool twoHeaded)
    {
        if (!byId.ContainsKey(from.Track) || !byId.ContainsKey(to.Track))
        {
            return (null, LegProblem.NoWay);
        }

        (IReadOnlyList<Track>? Tracks, LegProblem? Problem) withSignals = Between(from, to, twoHeaded, mayPassWithSignals);
        if (withSignals is not (null, LegProblem.NoWay))
        {
            return withSignals;
        }

        (IReadOnlyList<Track>? Tracks, LegProblem? Problem) withoutSignals = Between(from, to, twoHeaded, (_, _) => true);
        return withoutSignals.Tracks is null ? withoutSignals : (withoutSignals.Tracks, LegProblem.StationUnreachableWithSignals);
    }

    private (IReadOnlyList<Track>? Tracks, LegProblem? Problem) Between(TrainStation from, TrainStation to, bool twoHeaded, Func<TrackEnd, TrackEnd, bool> mayPass)
    {
        TrackEnd docked = entryOf(from);
        TrackEnd goal = entryOf(to);
        Dictionary<TrackEnd, double> remaining = RemainingTo(goal, mayPass);
        Way? ahead = BestFrom(Next(docked, mayPass), goal, remaining, mayPass);
        Way? behind = twoHeaded ? BestFrom(joinedTo[docked].Where(into => mayPass(docked, into)), goal, remaining, mayPass) : null;
        if (ahead is { Settled: false } || behind is { Settled: false })
        {
            return (null, LegProblem.EqualRoutes);
        }

        Way? chosen = (ahead, behind) switch
        {
            (null, null) => null,
            (_, null) => ahead,
            (null, _) => behind,
            _ when Math.Abs(ahead.Metres - behind.Metres) > TieMetres => ahead.Metres < behind.Metres ? ahead : behind,
            _ when ahead.Entered.Count != behind.Entered.Count => ahead.Entered.Count < behind.Entered.Count ? ahead : behind,
            _ => null,
        };

        return chosen is null
            ? (null, ahead is null && behind is null ? LegProblem.NoWay : LegProblem.EqualRoutes)
            : ([byId[from.Track], .. chosen.Entered.Select(end => byId[end.Track])], null);
    }

    private IEnumerable<TrackEnd> Next(TrackEnd entered, Func<TrackEnd, TrackEnd, bool> mayPass) =>
        joinedTo[entered.Opposite].Where(end => byId.ContainsKey(end.Track) && mayPass(entered.Opposite, end));

    private double Cost(TrackEnd entered) =>
        byId[entered.Track].LengthMetres + (stationTracks.Contains(entered.Track) ? StationPenaltyMetres : 0);

    private Dictionary<TrackEnd, double> RemainingTo(TrackEnd goal, Func<TrackEnd, TrackEnd, bool> mayPass)
    {
        Dictionary<TrackEnd, double> remaining = new() { [goal] = 0 };
        PriorityQueue<TrackEnd, double> queue = new();
        queue.Enqueue(goal, 0);
        while (queue.TryDequeue(out TrackEnd? entered, out double metres))
        {
            if (metres > remaining[entered])
            {
                continue;
            }

            foreach (TrackEnd left in joinedTo[entered].Where(end => byId.ContainsKey(end.Track) && mayPass(end, entered)))
            {
                TrackEnd before = left.Opposite;
                double through = metres + Cost(before);
                if (through < remaining.GetValueOrDefault(before, double.PositiveInfinity))
                {
                    remaining[before] = through;
                    queue.Enqueue(before, through);
                }
            }
        }

        return remaining;
    }

    private Way? BestFrom(IEnumerable<TrackEnd> starts, TrackEnd goal, Dictionary<TrackEnd, double> remaining, Func<TrackEnd, TrackEnd, bool> mayPass)
    {
        List<TrackEnd> firsts = [.. starts.Where(remaining.ContainsKey)];
        if (firsts.Count == 0)
        {
            return null;
        }

        double longest = firsts.Min(end => remaining[end]) + TieMetres;
        List<TrackEnd> path = [];
        HashSet<TrackEnd> onPath = [];
        Way? best = null;
        bool tied = false;
        int steps = 0;

        bool Walk(TrackEnd entered, double metres)
        {
            if (++steps > MostStepsPerSearch)
            {
                return false;
            }

            if (metres + remaining.GetValueOrDefault(entered, double.PositiveInfinity) > longest || !onPath.Add(entered))
            {
                return true;
            }

            path.Add(entered);
            bool finished = true;
            if (entered == goal)
            {
                if (best is null || path.Count < best.Entered.Count)
                {
                    best = new Way(metres, [.. path], Settled: true);
                    tied = false;
                }
                else if (path.Count == best.Entered.Count && !path.Select(end => end.Track).ToHashSet().SetEquals(best.Entered.Select(end => end.Track)))
                {
                    tied = true;
                }
            }
            else
            {
                finished = Next(entered, mayPass).All(next => Walk(next, metres + Cost(entered)));
            }

            path.RemoveAt(path.Count - 1);
            onPath.Remove(entered);
            return finished;
        }

        return firsts.All(first => Walk(first, 0)) && !tied ? best : new Way(0, [], Settled: false);
    }

    private sealed record Way(double Metres, IReadOnlyList<TrackEnd> Entered, bool Settled);
}
