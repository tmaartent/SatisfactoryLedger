namespace SatisfactoryLedger.World.Domain.Risks;

internal sealed class WaitCycleSearch<TPlace, TWaiter>
    where TPlace : notnull
    where TWaiter : notnull
{
    private readonly Dictionary<(TPlace From, TPlace Into), List<TWaiter>> waitingAt = [];

    private readonly Dictionary<TPlace, List<TPlace>> next;

    private readonly Dictionary<TPlace, int> rank;

    private WaitCycleSearch(IEnumerable<(TPlace From, TPlace Into, TWaiter Waiter)> steps)
    {
        foreach ((TPlace from, TPlace into, TWaiter waiter) in steps)
        {
            List<TWaiter> waiting = waitingAt.TryGetValue((from, into), out List<TWaiter>? known) ? known : waitingAt[(from, into)] = [];
            waiting.Add(waiter);
        }

        next = waitingAt.Keys.GroupBy(step => step.From).ToDictionary(group => group.Key, group => group.Select(step => step.Into).ToList());
        rank = next.Keys.Select((place, order) => (Place: place, Order: order)).ToDictionary(entry => entry.Place, entry => entry.Order);
    }

    public static IEnumerable<WaitCycle<TPlace, TWaiter>> In(IEnumerable<(TPlace From, TPlace Into, TWaiter Waiter)> steps)
    {
        WaitCycleSearch<TPlace, TWaiter> search = new(steps);
        return search.next.Keys
            .SelectMany(start => search.WaysBack([start], []))
            .DistinctBy(cycle => cycle.Places.ToHashSet(), HashSet<TPlace>.CreateSetComparer());
    }

    private static bool EachHasAWaiterOfItsOwn(List<List<TWaiter>> waiting)
    {
        Dictionary<TWaiter, int> holding = [];
        bool Assign(int step, HashSet<TWaiter> tried)
        {
            foreach (TWaiter waiter in waiting[step].Where(tried.Add))
            {
                if (!holding.TryGetValue(waiter, out int other) || Assign(other, tried))
                {
                    holding[waiter] = step;
                    return true;
                }
            }

            return false;
        }

        return Enumerable.Range(0, waiting.Count).All(step => Assign(step, []));
    }

    private IEnumerable<WaitCycle<TPlace, TWaiter>> WaysBack(List<TPlace> way, List<List<TWaiter>> waitingOnTheWay)
    {
        foreach (TPlace after in next.GetValueOrDefault(way[^1], []))
        {
            bool closes = EqualityComparer<TPlace>.Default.Equals(after, way[0]);
            if (!closes && (!rank.TryGetValue(after, out int order) || order < rank[way[0]] || way.Contains(after)))
            {
                continue;
            }

            List<List<TWaiter>> waiting = [.. waitingOnTheWay, waitingAt[(way[^1], after)]];
            if (!EachHasAWaiterOfItsOwn(waiting))
            {
                continue;
            }

            if (closes)
            {
                yield return new WaitCycle<TPlace, TWaiter>([.. way], waiting);
            }
            else
            {
                foreach (WaitCycle<TPlace, TWaiter> cycle in WaysBack([.. way, after], waiting))
                {
                    yield return cycle;
                }
            }
        }
    }
}
