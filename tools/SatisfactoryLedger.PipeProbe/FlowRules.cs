using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.PipeProbe;

internal static class FlowRules
{
    private const double InputPipeDipMetres = 1;

    private const double LevelWithinMetresOfEachOther = 0.5;

    public static IEnumerable<RuleResult> Run(PipeWorld world)
    {
        yield return Rule30(world);
        yield return Rule33(world);
        yield return SecondaryNotLowest(world);
        yield return ShortWithHeightGaps(world);
    }

    private static RuleResult Rule30(PipeWorld world)
    {
        List<(string Pipe, string Building, double End, double Lowest)> hits =
        [
            .. world.Inputs.Where(input => PipeWorld.IsSegment(world.Pieces[input.Pipe]))
                .Select(input => (input.Pipe, input.Building, End: world.EndBeside(input.Pipe, input.Building), Lowest: PipeWorld.BottomOf(world.Pieces[input.Pipe])))
                .Where(input => input.End - input.Lowest > InputPipeDipMetres),
        ];

        return new RuleResult(
            "30 (p. 13)", "A feed pipe below the input", hits.Count, "inputs",
            [.. hits.Select(hit => new Hit(hit.Pipe, FormattableString.Invariant(
                $"into {world.Describe(hit.Building)}: its lowest point {hit.End - hit.Lowest:0.0} m below its end at the input")))],
            [$"{world.Inputs.Count} inputs a pipe feeds; {world.Inputs.Count(input => !PipeWorld.IsSegment(world.Pieces[input.Pipe]))} of them straight from a junction, pump or buffer."]);
    }

    private static RuleResult Rule33(PipeWorld world)
    {
        List<(int Network, string Fluid, string Secondary, double Supply, double Demand)> hits = [];
        int fedBySecondary = 0;
        for (int index = 0; index < world.Networks.Count; index++)
        {
            IReadOnlySet<string> network = world.Networks[index];
            if (world.FluidOf(network) is not { } fluid)
            {
                continue;
            }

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
            if (supply > demand + 0.01)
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

    private static RuleResult SecondaryNotLowest(PipeWorld world)
    {
        List<(string Junction, List<string> Secondary, double At, List<string> Other, double OtherAt)> hits = [];
        int compared = 0;
        foreach (BuildableDocument junction in world.Pieces.Values.Where(piece => piece.Kind == LogisticsKind.PipeJunction))
        {
            if (world.FluidOf(world.Networks[world.NetworkOf(junction.Id)]) is not { } fluid || world.Gases.Contains(fluid))
            {
                continue;
            }

            List<(List<string> Sources, bool IsSecondary, double At)> arms =
            [
                .. world.Touching[junction.Id].Distinct()
                    .Select(arm => (Arm: arm, Sources: world.Feeds.Where(feed => world.ReachedWithoutPassing(arm, junction.Id).Contains(feed.Pipe))
                        .Select(feed => feed.Building).Distinct().Where(building => world.OutputRates(building).ContainsKey(fluid)).ToList()))
                    .Where(arm => arm.Sources.Count > 0)
                    .Select(arm => (arm.Sources, arm.Sources.All(source => world.MainProductOf(source) is { } main && main != fluid), world.EndBeside(arm.Arm, junction.Id))),
            ];
            foreach ((List<string> secondary, _, double at) in arms.Where(arm => arm.IsSecondary))
            {
                foreach ((List<string> other, _, double otherAt) in arms.Where(arm => !arm.IsSecondary && !arm.Sources.Intersect(secondary).Any()))
                {
                    compared++;
                    if (at > otherAt - LevelWithinMetresOfEachOther)
                    {
                        hits.Add((junction.Id, secondary, at, other, otherAt));
                    }
                }
            }
        }

        return new RuleResult(
            "VIP (p. 16)", "Secondary output comes in lowest", hits.Count, "pairs",
            [.. hits.Select(hit => new Hit(hit.Junction, FormattableString.Invariant(
                $"{Sources(world, hit.Secondary)} comes in at {world.Height(hit.Junction, hit.At)}, {Sources(world, hit.Other)} at {world.Height(hit.Junction, hit.OtherAt)}: {(hit.At > hit.OtherAt + LevelWithinMetresOfEachOther ? "higher, so it comes last" : "level, so it shares evenly")}")))],
            [$"{compared} pairs of a secondary output and another source coming in on different arms of one junction."]);
    }

    private static string Sources(PipeWorld world, List<string> sources) =>
        sources.Count == 1 ? world.Describe(sources[0]) : $"{world.Describe(sources[0])} and {sources.Count - 1} more";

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
