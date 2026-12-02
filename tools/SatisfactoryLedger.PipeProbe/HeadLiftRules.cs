using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Map;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.PipeProbe;

/// <summary>The rules that go by how high fluid reaches (BR-A22): 6, 10 and 17, with 18's buffer lift as an input.</summary>
internal static class HeadLiftRules
{
    /// <summary>How far below a top a reach must be to count as short: the save's heights are floats.</summary>
    private const double Tolerance = 0.05;

    public static IEnumerable<RuleResult> Run(PipeWorld world)
    {
        HashSet<string> gas = PipeReach.CarryingGas(world);
        List<BuildableDocument> segments = [.. world.Pieces.Values.Where(PipeWorld.IsSegment)];

        Dictionary<string, double> today = PipeReach.Reaches(world, ReachScenario.Today, gas);
        Dictionary<string, double> design = PipeReach.Reaches(world, ReachScenario.Design(BufferFill.AsSaved), gas);
        Dictionary<string, double> max = PipeReach.Reaches(world, ReachScenario.Max(BufferFill.AsSaved), gas);
        Dictionary<string, double> maxNoBuffers = PipeReach.Reaches(world, ReachScenario.Max(BufferFill.None), gas);
        Dictionary<string, double> maxFull = PipeReach.Reaches(world, ReachScenario.Max(BufferFill.Full), gas);
        Dictionary<string, double> maxUnpowered = PipeReach.Reaches(world, ReachScenario.Max(BufferFill.AsSaved, unpoweredPumpsLift: false), gas);

        HashSet<string> Short(Dictionary<string, double> reaches) =>
        [
            .. segments.Where(segment => reaches.TryGetValue(segment.Id, out double reach) && reach < PipeWorld.TopOf(segment) - Tolerance)
                .Select(segment => segment.Id),
        ];

        yield return Rule6(world, segments, gas, max, maxUnpowered);
        yield return Rule10(
            world,
            segments,
            gas,
            new ShortCounts(Short(today), Short(design), Short(max), Short(maxNoBuffers), Short(maxFull)),
            (today, design, max));
        yield return Rule17(world, gas);
    }

    /// <summary>Rule 6: a pump with no power line, and the pieces fluid no longer reaches when it lifts 0 m.</summary>
    private static RuleResult Rule6(
        PipeWorld world, List<BuildableDocument> segments, HashSet<string> gas, Dictionary<string, double> powered, Dictionary<string, double> unpowered)
    {
        List<BuildableDocument> pumps = [.. world.Pieces.Values.Where(PipeWorld.IsPump)];
        List<BuildableDocument> without = [.. pumps.Where(pump => pump.HasPowerConnection == false)];
        List<BuildableDocument> lost =
        [
            .. segments.Where(segment =>
                powered.TryGetValue(segment.Id, out double was) && was >= PipeWorld.TopOf(segment) - Tolerance
                && (!unpowered.TryGetValue(segment.Id, out double now) || now < PipeWorld.TopOf(segment) - Tolerance)),
        ];

        return new RuleResult(
            "6 (pp. 5, 7)", "A pump without power", without.Count, "pumps",
            [.. without.Select(pump => new Hit(pump.Id, $"{world.Describe(pump.Id)}"))],
            [
                $"{pumps.Count} pumps in all; {pumps.Count(pump => pump.HasPowerConnection is null)} whose power line the save doesn't say.",
                $"Of the hits, on a gas network: {without.Count(pump => gas.Contains(pump.Id))}.",
                $"Pipes fluid reaches at the max head lift only while those pumps lift: {lost.Count}, in {lost.Select(segment => world.NetworkOf(segment.Id)).Distinct().Count()} networks.",
            ]);
    }

    /// <summary>
    /// Rule 10: a piece above the design head lift but within the max: near the limit. The finding "short of head lift"
    /// moves to the max. Buffers lift as full as the save says (rule 18); set beside today's count, none and all full.
    /// </summary>
    private static RuleResult Rule10(
        PipeWorld world,
        List<BuildableDocument> segments,
        HashSet<string> gas,
        ShortCounts counts,
        (Dictionary<string, double> Today, Dictionary<string, double> Design, Dictionary<string, double> Max) reaches)
    {
        List<string> near = [.. counts.Design.Except(counts.Max)];
        int NetworksOf(IEnumerable<string> pieces) => pieces.Select(world.NetworkOf).Distinct().Count();
        IReadOnlyDictionary<string, double> app = PipeHeadLifts.ToSpare(world.Snapshot);
        List<BuildableDocument> unreached = [.. segments.Where(segment => !reaches.Today.ContainsKey(segment.Id) && !gas.Contains(segment.Id))];
        int unfed = unreached.Count(segment => !world.Networks[world.NetworkOf(segment.Id)].Overlaps(world.Fed));

        return new RuleResult(
            "10 (p. 5)", "Near the limit", near.Count, "pipes",
            [
                .. near.Select(id => new Hit(id, FormattableString.Invariant(
                    $"pipe: top {world.Height(id, PipeWorld.TopOf(world.Pieces[id]))}, fluid reaches {world.Height(id, reaches.Design[id])} at the design head lift, {world.Height(id, reaches.Max[id])} at the max"))),
            ],
            [
                $"Near the limit: {near.Count} pipes in {NetworksOf(near)} networks.",
                $"Short of head lift (the finding): today {counts.Today.Count} pipes in {NetworksOf(counts.Today)} networks "
                    + $"(the app's own estimate: {app.Count(spare => spare.Value < 0)}); at the max {counts.Max.Count} in {NetworksOf(counts.Max)} networks; "
                    + $"at the max without buffer lift {counts.MaxNoBuffers.Count} in {NetworksOf(counts.MaxNoBuffers)}; "
                    + $"with every buffer full {counts.MaxFull.Count} in {NetworksOf(counts.MaxFull)}. "
                    + $"In networks a fluid output feeds: today {counts.Today.Count(world.IsFed)}, at the max {counts.Max.Count(world.IsFed)}.",
                $"Pipes: {segments.Count}; on a gas network {segments.Count(segment => gas.Contains(segment.Id))}; fluid reaches today "
                    + $"{segments.Count(segment => reaches.Today.ContainsKey(segment.Id))}, at the max with buffers as saved "
                    + $"{segments.Count(segment => reaches.Max.ContainsKey(segment.Id))}. Of the {unreached.Count} liquid pipes it doesn't reach today, "
                    + $"{unfed} are in a network no output feeds.",
                $"Buffers holding fluid in the save: {world.Pieces.Values.Count(piece => world.FillOf(piece) > 0)} of "
                    + $"{world.Pieces.Values.Count(piece => piece.Kind == LogisticsKind.FluidBuffer)}.",
            ]);
    }

    /// <summary>Rule 17: a fluid buffer whose top is above how high fluid reaches at it, from everything but itself.</summary>
    private static RuleResult Rule17(PipeWorld world, HashSet<string> gas)
    {
        List<BuildableDocument> buffers = [.. world.Pieces.Values.Where(piece => piece.Kind == LogisticsKind.FluidBuffer)];
        List<(BuildableDocument Buffer, double Reach, double Top)> tooHigh = [];
        int unreached = 0;
        int onGas = 0;
        foreach (BuildableDocument buffer in buffers)
        {
            if (gas.Contains(buffer.Id))
            {
                onGas++;
                continue;
            }

            // Other buffers lift as much as they hold in the save (rule 18).
            Dictionary<string, double> reaches = PipeReach.Reaches(world, ReachScenario.Max(BufferFill.AsSaved), gas, leaveOut: buffer.Id);
            double top = PipeWorld.TopOf(buffer) + PipeReach.BufferHeight(buffer.ClassName);
            if (!reaches.TryGetValue(buffer.Id, out double reach))
            {
                unreached++;
            }
            else if (reach < top - Tolerance)
            {
                tooHigh.Add((buffer, reach, top));
            }
        }

        return new RuleResult(
            "17 (p. 9)", "A buffer too high to fill", tooHigh.Count, "buffers",
            [
                .. tooHigh.Select(hit => new Hit(hit.Buffer.Id, FormattableString.Invariant(
                    $"{world.Describe(hit.Buffer.Id)}: top {world.Height(hit.Buffer.Id, hit.Top)}, fluid reaches {world.Height(hit.Buffer.Id, hit.Reach)}, {world.FillOf(hit.Buffer) ?? 0:P0} full"))),
            ],
            [
                $"{buffers.Count} buffers: {onGas} on a gas network, {unreached} nothing else feeds (no reach to judge).",
                $"Reach at the max head lift, the other buffers as full as saved. Of the hits, {tooHigh.Count(hit => world.FillOf(hit.Buffer) >= 0.99)} are full in the save.",
            ]);
    }
}
