namespace SatisfactoryLedger.World.Domain.VehiclePaths;

internal sealed class Joined<T>
    where T : notnull
{
    private readonly Dictionary<T, T> leaderOf = [];

    public void Add(T member) => leaderOf.TryAdd(member, member);

    public void Join(T a, T b)
    {
        T leaderA = LeaderOf(a);
        T leaderB = LeaderOf(b);
        if (!EqualityComparer<T>.Default.Equals(leaderA, leaderB))
        {
            leaderOf[leaderB] = leaderA;
        }
    }

    public IEnumerable<IReadOnlySet<T>> Groups() =>
        leaderOf.Keys.ToList().GroupBy(LeaderOf).Select(group => (IReadOnlySet<T>)group.ToHashSet());

    private T LeaderOf(T member)
    {
        if (!leaderOf.TryGetValue(member, out T? leader))
        {
            leaderOf[member] = member;
            return member;
        }

        if (EqualityComparer<T>.Default.Equals(leader, member))
        {
            return member;
        }

        T root = LeaderOf(leader);
        leaderOf[member] = root;
        return root;
    }
}
