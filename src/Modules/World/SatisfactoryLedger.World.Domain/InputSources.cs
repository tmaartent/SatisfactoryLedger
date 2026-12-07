using SatisfactoryLedger.World.Domain.Tracing;

namespace SatisfactoryLedger.World.Domain;

public sealed class InputSources
{
    private readonly WorldGraph world;
    private readonly FlowReadings readings;

    private readonly Dictionary<(BuildableId At, ItemId Item), Dictionary<BuildableId, double>> remembered = [];

    private readonly HashSet<BuildableId> passed = [];

    internal InputSources(WorldGraph world, FlowReadings readings)
    {
        this.world = world;
        this.readings = readings;
    }

    public static IReadOnlyDictionary<BuildableId, double> Of(
        WorldGraph world, BuildableId to, ItemId item, double perMinute, FlowReadings readings) =>
        new InputSources(world, readings).Of(to, item, perMinute);

    internal IReadOnlyDictionary<BuildableId, double> Of(BuildableId to, ItemId item, double perMinute) =>
        PartsOf(to, item).Parts.ToDictionary(start => start.Key, start => start.Value * perMinute);

    private Walked PartsOf(BuildableId at, ItemId item)
    {
        if (remembered.TryGetValue((at, item), out Dictionary<BuildableId, double>? known))
        {
            return new Walked(known, MetPath: false);
        }

        Walked walked = WalkFrom(at, item);
        if (!walked.MetPath)
        {
            remembered[(at, item)] = walked.Parts;
        }

        return walked;
    }

    private Walked WalkFrom(BuildableId at, ItemId item)
    {
        if (world.Find(at) is not Logistics)
        {
            return new Walked(new() { [at] = 1 }, MetPath: false);
        }

        if (!world.Upstream(at).Any())
        {
            return new Walked(new() { [at] = 1 }, MetPath: false);
        }

        bool metPath = false;
        List<(Dictionary<BuildableId, double> Parts, double Weight)> branches = [];
        passed.Add(at);
        try
        {
            foreach (BuildableId from in world.Upstream(at).Select(from => from.Id).Distinct())
            {
                if (passed.Contains(from))
                {
                    metPath = true;
                    continue;
                }

                Walked upstream = PartsOf(from, item);
                metPath |= upstream.MetPath;
                if (upstream.Parts.Count > 0)
                {
                    branches.Add((upstream.Parts, readings.OutOf(from, item)));
                }
            }
        }
        finally
        {
            passed.Remove(at);
        }

        double total = branches.Sum(branch => branch.Weight);
        Dictionary<BuildableId, double> fractions = [];
        foreach ((Dictionary<BuildableId, double> parts, double weight) in branches)
        {
            double share = total > 0 ? weight / total : 1.0 / branches.Count;
            foreach ((BuildableId start, double part) in parts)
            {
                fractions[start] = fractions.GetValueOrDefault(start) + part * share;
            }
        }

        return new Walked(fractions, metPath);
    }

    private readonly record struct Walked(Dictionary<BuildableId, double> Parts, bool MetPath);
}
