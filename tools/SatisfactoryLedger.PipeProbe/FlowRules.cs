using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.PipeProbe;

/// <summary>
/// The rules that go by what an input's pipe does or what a network's outputs and inputs make and take: 30, 33 and
/// "Secondary output comes in lowest". And the count "Can a fluid model predict a pipe's fill order and overflow?" asked for: short networks with height gaps.
/// </summary>
internal static class FlowRules
{
    /// <summary>How far below its end at the machine an input's pipe may dip before rule 30 hits, in metres.</summary>
    private const double Dip = 1;

    /// <summary>How near two pipe ends at a junction count as level, in metres: a port sits 1 m above or below the centre.</summary>
    private const double Level = 0.5;

    public static IEnumerable<RuleResult> Run(PipeWorld world)
    {
        yield return Rule30(world);
        yield return Rule33(world);
        yield return SecondaryNotLowest(world);
        yield return ShortWithHeightGaps(world);
    }

    /// <summary>Rule 30: an input's own pipe whose lowest point is more than 1 m below its end at the machine.</summary>
    private static RuleResult Rule30(PipeWorld world)
    {
        List<(string Pipe, string Building, double End, double Lowest)> hits =
        [
            .. world.Inputs.Where(input => PipeWorld.IsSegment(world.Pieces[input.Pipe]))
                .Select(input => (input.Pipe, input.Building, End: world.EndBeside(input.Pipe, input.Building), Lowest: PipeWorld.BottomOf(world.Pieces[input.Pipe])))
                .Where(input => input.End - input.Lowest > Dip),
        ];

        return new RuleResult(
            "30 (p. 13)", "A feed pipe below the input", hits.Count, "inputs",
            [.. hits.Select(hit => new Hit(hit.Pipe, FormattableString.Invariant(
                $"into {world.Describe(hit.Building)}: its lowest point {hit.End - hit.Lowest:0.0} m below its end at the input")))],
            [$"{world.Inputs.Count} inputs a pipe feeds; {world.Inputs.Count(input => !PipeWorld.IsSegment(world.Pieces[input.Pipe]))} of them straight from a junction, pump or buffer."]);
    }

    /// <summary>
    /// Rule 33: a network fed by a machine's secondary output and by another source of the same fluid, whose outputs can
    /// put in more than its inputs take.
    /// </summary>
    private static RuleResult Rule33(PipeWorld world)
    {
        List<(int Network, string Fluid, string Secondary, double Supply, double Demand)> hits = [];
        int fedBySecondary = 0;
        HashSet<string> lowest = [.. Entries(world).Where(entry => entry.Others.All(other => entry.At <= other.At - Level)).Select(entry => entry.Secondary)];
        for (int index = 0; index < world.Networks.Count; index++)
        {
            IReadOnlySet<string> network = world.Networks[index];
            if (world.FluidOf(network) is not { } fluid)
            {
                continue;
            }

            // The buildings that put this network's fluid in: another source is another of them.
            List<string> feeders =
            [
                .. world.Feeds.Where(feed => network.Contains(feed.Pipe)).Select(feed => feed.Building).Distinct()
                    .Where(building => world.OutputRates(building).ContainsKey(fluid)),
            ];
            List<string> secondary = [.. feeders.Where(building => world.MainProductOf(building) is { } main && main != fluid)];
            if (secondary.Count == 0)
            {
                continue;
            }

            fedBySecondary++;
            if (feeders.Count < 2)
            {
                continue;
            }

            double supply = feeders.Sum(building => world.OutputRates(building).GetValueOrDefault(fluid));
            double demand = world.Inputs.Where(input => network.Contains(input.Pipe)).Select(input => input.Building).Distinct()
                .Sum(building => world.InputRates(building).GetValueOrDefault(fluid));
            // When every secondary output comes in lowest, the other source gives way, not the machine (#133, 2026-12-07).
            if (supply > demand + 0.01 && secondary.Any(building => !lowest.Contains(building)))
            {
                hits.Add((index, fluid, world.Feeds.First(feed => feed.Building == secondary[0] && network.Contains(feed.Pipe)).Pipe, supply, demand));
            }
        }

        int twoFluidOutputs = world.Snapshot.Recipes.Count(recipe => recipe.Outputs.Count(output => world.Fluids.Contains(output.Item)) >= 2);
        HashSet<string> fluids = [.. world.Catalog.Copy.Items.Where(item => item.IsFluid).Select(item => item.Id)];
        List<string> inGame =
        [
            .. world.Catalog.Copy.Recipes.Where(recipe => recipe.Outputs.Count(output => fluids.Contains(output.ItemId)) >= 2)
                .Select(recipe => $"{world.Catalog.NameOf(recipe.Id)}: {string.Join(", ", recipe.Outputs.Select(output => world.Catalog.NameOf(output.ItemId)))}"),
        ];
        return new RuleResult(
            "33 (p. 14)", "A secondary output fed back", hits.Count, "networks",
            [.. hits.Select(hit => new Hit(hit.Secondary, FormattableString.Invariant(
                $"{world.Catalog.NameOf(hit.Fluid)}: {world.Describe(world.Feeds.First(feed => feed.Pipe == hit.Secondary).Building)} and others put in {hit.Supply:0}, inputs take {hit.Demand:0} m³/min")))],
            [
                $"{fedBySecondary} networks a secondary output feeds.",
                $"Recipes with two fluid outputs, to check \"the main product is the first output\" on: {twoFluidOutputs} in the save; "
                    + $"in the Docs file, outputs in mProduct order: {(inGame.Count == 0 ? "none" : string.Join("; ", inGame))}.",
            ]);
    }

    /// <summary>
    /// Secondary output comes in lowest (VIP, p. 16; #129, amended on #133 2026-12-07): each machine's secondary output is
    /// judged at the junction its own pipe first reaches, where it enters the network, against the arms there that carry
    /// another source of the same liquid. Higher, it comes last; level, the junction shares evenly. Further along a
    /// pipe its liquid is already in, so nothing more is judged there. An arm that also reaches the secondary output
    /// itself is joined to it by a loop, and isn't compared.
    /// </summary>
    private static RuleResult SecondaryNotLowest(PipeWorld world)
    {
        List<(string Junction, string Secondary, double At, List<string> Other, double OtherAt)> hits = [];
        List<Entry> entries = Entries(world);
        foreach (Entry entry in entries)
        {
            foreach ((List<string> other, double otherAt) in entry.Others.Where(other => entry.At > other.At - Level))
            {
                hits.Add((entry.Junction, entry.Secondary, entry.At, other, otherAt));
            }
        }

        return new RuleResult(
            "VIP (p. 16)", "Secondary output comes in lowest", hits.Count, "pairs",
            [.. hits.Select(hit => new Hit(hit.Junction, FormattableString.Invariant(
                $"{world.Describe(hit.Secondary)} comes in at {world.Height(hit.Junction, hit.At)}, {Sources(world, hit.Other)} at {world.Height(hit.Junction, hit.OtherAt)}: {(hit.At > hit.OtherAt + Level ? "higher, so it comes last" : "level, so it shares evenly")}")))],
            [$"{entries.Count} secondary outputs whose pipe reaches a junction with another source of the same liquid."]);
    }

    /// <summary>Where a secondary output enters its network: the first junction its pipe reaches, and the other sources' arms there.</summary>
    private sealed record Entry(string Secondary, string Junction, double At, List<(List<string> Sources, double At)> Others);

    private static List<Entry> Entries(PipeWorld world)
    {
        List<Entry> entries = [];
        foreach ((string pipe, string building) in world.Feeds)
        {
            // Heights order a liquid, not a gas: a gas network has no head lift (BR-A22).
            if (world.FluidOf(world.Networks[world.NetworkOf(pipe)]) is not { } fluid || world.Gases.Contains(fluid)
                || !world.OutputRates(building).ContainsKey(fluid) || world.MainProductOf(building) is not { } main || main == fluid
                || FirstJunction(world, pipe) is not var (junction, arm))
            {
                continue;
            }

            List<(List<string> Sources, double At)> others =
            [
                .. world.Touching[junction].Distinct().Where(other => other != arm)
                    .Select(other => (Arm: other, Sources: world.Feeds.Where(feed => world.Side(other, junction).Contains(feed.Pipe))
                        .Select(feed => feed.Building).Distinct().Where(source => world.OutputRates(source).ContainsKey(fluid)).ToList()))
                    .Where(other => !other.Sources.Contains(building) && other.Sources.Any(source => world.MainProductOf(source) == fluid || world.MainProductOf(source) is null))
                    .Select(other => (other.Sources, world.EndBeside(other.Arm, junction))),
            ];
            if (others.Count > 0)
            {
                entries.Add(new Entry(building, junction, world.EndBeside(arm, junction), others));
            }
        }

        return entries;
    }

    /// <summary>The first junction a pipe run reaches from <paramref name="pipe"/>, and the piece it comes in by; null when none.</summary>
    private static (string Junction, string Arm)? FirstJunction(PipeWorld world, string pipe)
    {
        HashSet<string> seen = new(StringComparer.Ordinal) { pipe };
        Queue<string> next = new([pipe]);
        while (next.TryDequeue(out string? piece))
        {
            foreach (string touching in world.Touching[piece].Where(seen.Add))
            {
                if (world.Pieces[touching].Kind == LogisticsKind.PipeJunction)
                {
                    return (touching, piece);
                }

                next.Enqueue(touching);
            }
        }

        return null;
    }

    /// <summary>The sources beyond one arm: the first by name, and how many more.</summary>
    private static string Sources(PipeWorld world, List<string> sources) =>
        sources.Count == 1 ? world.Describe(sources[0]) : $"{world.Describe(sources[0])} and {sources.Count - 1} more";

    /// <summary>
    /// For "Can a fluid model predict a pipe's fill order and overflow?": networks whose outputs put in less than their
    /// inputs take (short, where fill order decides who gets fluid), and of those, how many have inputs whose pipe ends
    /// differ in height by 8 m or 10 m or more.
    /// </summary>
    private static RuleResult ShortWithHeightGaps(PipeWorld world)
    {
        List<(int Network, double Supply, double Demand, double Gap)> shortOnes = [];
        int known = 0;
        for (int index = 0; index < world.Networks.Count; index++)
        {
            IReadOnlySet<string> network = world.Networks[index];
            List<(string Pipe, string Building)> inputs = [.. world.Inputs.Where(input => network.Contains(input.Pipe))];
            List<string> feeders = [.. world.Feeds.Where(feed => network.Contains(feed.Pipe)).Select(feed => feed.Building).Distinct()];
            if (world.FluidOf(network) is not { } fluid || inputs.Count < 2 || feeders.Count == 0
                || feeders.Any(building => world.OutputRates(building).Count == 0)
                || inputs.Any(input => world.InputRates(input.Building).Count == 0))
            {
                continue;
            }

            known++;
            double supply = feeders.Sum(building => world.OutputRates(building).GetValueOrDefault(fluid));
            double demand = inputs.Select(input => input.Building).Distinct().Sum(building => world.InputRates(building).GetValueOrDefault(fluid));
            if (supply < demand - 0.01)
            {
                List<double> ends = [.. inputs.Select(input => world.EndBeside(input.Pipe, input.Building))];
                shortOnes.Add((index, supply, demand, ends.Max() - ends.Min()));
            }
        }

        List<(int Network, double Supply, double Demand, double Gap)> gapped = [.. shortOnes.Where(network => network.Gap >= 8).OrderByDescending(network => network.Gap)];
        return new RuleResult(
            "#107", "Short networks with height gaps", gapped.Count, "networks (gap 8 m or more)",
            [.. gapped.Select(network => new Hit(world.Networks[network.Network].First(), FormattableString.Invariant(
                $"puts in {network.Supply:0}, takes {network.Demand:0} m³/min; inputs {network.Gap:0.0} m apart")))],
            [
                $"{known} networks with two or more inputs whose rates are known; {shortOnes.Count} of them short.",
                $"Short with inputs 10 m or more apart: {shortOnes.Count(network => network.Gap >= 10)}.",
            ]);
    }
}
