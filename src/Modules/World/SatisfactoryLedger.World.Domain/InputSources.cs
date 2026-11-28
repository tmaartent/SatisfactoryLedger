using SatisfactoryLedger.World.Domain.Tracing;

namespace SatisfactoryLedger.World.Domain;

/// <summary>
/// Where what arrives over a factory's input comes from (decided 2026-11-11), the mirror of
/// <see cref="OutputDestinations"/>. Its line is followed upstream through logistics to its starts: the machines and
/// providers that put the item on it, a container nothing feeds, or a belt that starts at nothing. Where lines merged,
/// what arrives came from each in proportion to what it brings.
/// </summary>
/// <remarks>
/// One instance walks the lines of one world and analysis, and remembers each buildable's result per item for as long
/// as it lives (card F, decided 2026-11-28): a factory's handovers keep one for all their inputs, whose lines upstream
/// are often the same.
/// </remarks>
public sealed class InputSources
{
    private readonly WorldGraph world;
    private readonly FlowReadings readings;

    /// <summary>
    /// What part of what arrives at a buildable comes from each start, per buildable and item, for the buildables whose
    /// walk met no buildable already on the path. Nothing upstream of such a buildable lies on a path to it (a loop
    /// through it would have met the path), so its parts are the same whichever way the walk came. A result cut short by
    /// a loop is never stored: it depends on where the walk came from. The parts stored are only read, never changed.
    /// </summary>
    private readonly Dictionary<(BuildableId At, ItemId Item), Dictionary<BuildableId, double>> remembered = [];

    /// <summary>
    /// The buildables on the path from where the walk started to where it is now. Each one adds itself before it goes
    /// further upstream and takes itself off again after, so the path is never copied.
    /// </summary>
    private readonly HashSet<BuildableId> passed = [];

    /// <param name="readings">The analysis: each branch weighs what it sends on of the item (<see cref="FlowReadings.OutOf"/>).</param>
    internal InputSources(WorldGraph world, FlowReadings readings)
    {
        this.world = world;
        this.readings = readings;
    }

    /// <summary>
    /// How much of the <paramref name="perMinute"/> of <paramref name="item"/> arriving at <paramref name="to"/> comes
    /// from each start of its line. A line that only leads back to where the walk passed (a loop) brings nothing of its
    /// own: its share goes to the others.
    /// </summary>
    /// <param name="readings"><inheritdoc cref="InputSources(WorldGraph, FlowReadings)" path="/param[@name='readings']"/></param>
    public static IReadOnlyDictionary<BuildableId, double> Of(
        WorldGraph world, BuildableId to, ItemId item, double perMinute, FlowReadings readings) =>
        new InputSources(world, readings).Of(to, item, perMinute);

    /// <summary>
    /// As <see cref="Of(WorldGraph, BuildableId, ItemId, double, FlowReadings)"/>, reusing what earlier walks of this
    /// instance found upstream.
    /// </summary>
    internal IReadOnlyDictionary<BuildableId, double> Of(BuildableId to, ItemId item, double perMinute) =>
        PartsOf(to, item).Parts.ToDictionary(start => start.Key, start => start.Value * perMinute);

    /// <summary>
    /// What part of what arrives at <paramref name="at"/> comes from each start: parts that add up to 1, or none for a
    /// loop, remembered where it may be. <see cref="Walked.MetPath"/> says whether the walk met a buildable already on
    /// the path, here or anywhere upstream.
    /// </summary>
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

    /// <summary>Walks upstream from <paramref name="at"/>, asking <see cref="PartsOf"/> for each buildable it comes from.</summary>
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
            // Each upstream buildable is checked against the path only after its sibling before it has taken itself
            // off again: the same path the walk saw when it copied it at every step.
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

    /// <summary>What part of what arrives at a buildable comes from each start, and whether its walk met the path.</summary>
    private readonly record struct Walked(Dictionary<BuildableId, double> Parts, bool MetPath);
}
