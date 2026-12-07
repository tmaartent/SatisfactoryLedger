namespace SatisfactoryLedger.World.Domain.Tracing;

internal sealed class TraceStarts
{
    public const int MostSteps = 12;

    public const double Tolerance = 1e-3;

    private readonly List<TraceStart> _starts = [];
    private readonly HashSet<string> _keys = new(StringComparer.Ordinal);

    public IReadOnlyList<TraceStart> All => _starts;

    public int Found { get; private set; }

    public void Add(TraceStart start)
    {
        Found++;
        string key = $"{start.Cause}|{start.Item.Id}|{string.Join(",", start.At.Select(id => id.Id).Order(StringComparer.Ordinal))}";
        if (_keys.Add(key))
        {
            _starts.Add(start);
        }
    }

    public static TraceStart Bottleneck(
        WorldGraph world, FlowReadings readings, BuildableId conduit, ItemId item, IReadOnlyList<TraceStep> path, IReadOnlyCollection<TransportTier> tiers)
    {
        Logistics? logistics = world.Find(conduit) as Logistics;
        return new TraceStart(TraceCause.BeltFull, item, [conduit], path, logistics?.Capacity?.ToDouble() ?? 0)
        {
            MoreCapacity = logistics is null ? null : MoreCapacity.For(logistics, readings.OfferedMore(conduit), tiers),
        };
    }

    public static bool Matters(double amount, double of) => amount > Math.Max(Tolerance, of * 0.01);

    public static IReadOnlyDictionary<BuildableId, double> Rounded(Dictionary<BuildableId, double> amounts) =>
        amounts.Where(entry => entry.Value > Tolerance).ToDictionary(entry => entry.Key, entry => Math.Round(entry.Value, 6));
}
