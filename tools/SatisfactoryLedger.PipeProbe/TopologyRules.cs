using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.PipeProbe;

internal static class TopologyRules
{
    private const double Mk2CapacityPerMinute = 600;

    public static IEnumerable<RuleResult> Run(PipeWorld world)
    {
        HashSet<string> fed = [.. world.Fed];
        yield return Rule7(world);
        yield return Backwards(world, fed, "14 (p. 7)", "A pump built backwards", PipeWorld.IsPump, "pumps");
        yield return Backwards(world, fed, "21 (p. 10)", "A valve built backwards", PipeWorld.IsValve, "valves");
        yield return Rule20(world, fed);
        yield return Rule23(world, fed);
        yield return Rule24And32(world, fed);
        yield return JunctionsAtHeights(world, fed);
    }

    private static RuleResult Rule7(PipeWorld world)
    {
        HashSet<string> gas = PipeReach.CarryingGas(world);
        List<(int Network, string Gas, List<string> Buffers)> hits = [];
        for (int index = 0; index < world.Networks.Count; index++)
        {
            IReadOnlySet<string> network = world.Networks[index];
            List<string> buffers = [.. network.Where(id => world.Pieces[id].Kind == LogisticsKind.FluidBuffer)];
            if (buffers.Count > 0 && network.Overlaps(gas))
            {
                string held = network.SelectMany(id => world.Pieces[id].Contents?.Keys ?? Enumerable.Empty<string>()).First(world.Gases.Contains);
                hits.Add((index, held, buffers));
            }
        }

        int gasNetworks = world.Networks.Count(network => network.Overlaps(gas));
        return new RuleResult(
            "7 (p. 5)", "A fluid buffer on a gas network", hits.Count, "networks",
            [.. hits.Select(hit => new Hit(hit.Buffers[0], $"carries {world.Catalog.NameOf(hit.Gas)}: {hit.Buffers.Count} buffers"))],
            [$"{gasNetworks} networks carry a gas."]);
    }

    private static RuleResult Backwards(PipeWorld world, HashSet<string> fed, string rule, string name, Func<BuildableDocument, bool> isOne, string unit)
    {
        List<BuildableDocument> all = [.. world.Pieces.Values.Where(isOne)];
        List<BuildableDocument> backwards = [];
        int noOutlet = 0;
        int bothSides = 0;
        int neither = 0;
        foreach (BuildableDocument piece in all)
        {
            string? inlet = world.Touching[piece.Id].FirstOrDefault(other => other != piece.PumpsInto);
            if (piece.PumpsInto is not { } outlet || inlet is null)
            {
                noOutlet++;
                continue;
            }

            bool outletFed = world.ReachedWithoutPassing(outlet, piece.Id).Overlaps(fed);
            bool inletFed = world.ReachedWithoutPassing(inlet, piece.Id).Overlaps(fed);
            switch (outletFed, inletFed)
            {
                case (true, false):
                    backwards.Add(piece);
                    break;
                case (true, true):
                    bothSides++;
                    break;
                case (false, false):
                    neither++;
                    break;
            }
        }

        return new RuleResult(
            rule, name, backwards.Count, unit,
            [.. backwards.Select(piece => new Hit(piece.Id, $"{world.Describe(piece.Id)}"))],
            [$"{all.Count} in all: {bothSides} with an output on both sides, {neither} with none on either, {noOutlet} not linked on both ports."]);
    }

    private static RuleResult Rule20(PipeWorld world, HashSet<string> fed)
    {
        List<(string Through, string Behind)> hits = [];
        foreach (BuildableDocument buffer in world.Pieces.Values.Where(piece => piece.Kind == LogisticsKind.FluidBuffer))
        {
            List<string> ports = [.. world.Touching[buffer.Id].Distinct()];
            if (ports.Count < 2)
            {
                continue;
            }

            IReadOnlySet<string> network = world.Networks[world.NetworkOf(buffer.Id)];
            List<HashSet<string>> sides = [.. ports.Select(port => world.ReachedWithoutPassing(port, buffer.Id))];
            foreach (HashSet<string> source in sides.Where(side => side.Overlaps(fed)))
            {
                foreach (string other in network.Where(id => id != buffer.Id && world.Pieces[id].Kind == LogisticsKind.FluidBuffer && !source.Contains(id)))
                {
                    hits.Add((buffer.Id, other));
                }
            }
        }

        List<string> through = [.. hits.Select(hit => hit.Through).Distinct()];
        return new RuleResult(
            "20 (p. 9)", "Buffers in series", through.Count, "buffers fluid must pass through",
            [.. through.Select(id => new Hit(id, $"{world.Describe(id)}: {hits.Count(hit => hit.Through == id)} buffers behind it"))],
            [$"{hits.Count} pairs of a buffer and one behind it."]);
    }

    private static RuleResult Rule23(PipeWorld world, HashSet<string> fed)
    {
        List<(string Junction, string What)> hits = [];
        int withValve = 0;
        foreach (BuildableDocument junction in world.Pieces.Values.Where(piece => piece.Kind == LogisticsKind.PipeJunction))
        {
            List<string> leaving = [.. world.Touching[junction.Id].Distinct().Where(branch => !world.ReachedWithoutPassing(branch, junction.Id).Overlaps(fed))];
            List<BuildableDocument?> valves = [.. leaving.Select(branch => ValveOn(world, branch, junction.Id))];
            if (valves.Any(valve => valve is not null))
            {
                withValve++;
            }

            if (valves.Any(valve => valve is not null) && valves.Any(valve => valve is null))
            {
                hits.Add((junction.Id, $"junction: {valves.Count(valve => valve is not null)} branches with a valve, {valves.Count(valve => valve is null)} without"));
            }
            else if (valves.Count > 0 && valves.All(valve => valve?.FlowLimit is not null))
            {
                double limits = valves.Sum(valve => (double)valve!.FlowLimit!.Value) * PipeWorld.SecondsPerMinute;
                double coming = world.SupplyOf(world.Networks[world.NetworkOf(junction.Id)]);
                if (limits < coming - 0.01)
                {
                    hits.Add((junction.Id, FormattableString.Invariant($"junction: its branches' limits add up to {limits:0}, the network's outputs put in {coming:0}")));
                }
            }
        }

        int limited = world.Pieces.Values.Count(piece => PipeWorld.IsValve(piece) && piece.FlowLimit is not null);
        return new RuleResult(
            "23 (p. 10)", "An unlimited branch at a junction", hits.Count, "junctions",
            [.. hits.Select(hit => new Hit(hit.Junction, hit.What))],
            [$"{withValve} junctions with a valve on a branch leaving them; {limited} valves have a limit set."]);
    }

    private static BuildableDocument? ValveOn(PipeWorld world, string branch, string junction) =>
        Branch(world, branch, junction).FirstOrDefault(PipeWorld.IsValve);

    private static List<BuildableDocument> Branch(PipeWorld world, string branch, string junction)
    {
        HashSet<string> seen = new(StringComparer.Ordinal) { junction, branch };
        List<BuildableDocument> pieces = [];
        Queue<string> walking = new([branch]);
        while (walking.TryDequeue(out string? next))
        {
            BuildableDocument piece = world.Pieces[next];
            pieces.Add(piece);
            if (piece.Kind != LogisticsKind.Pipe)
            {
                continue;
            }

            foreach (string other in world.Touching[next].Where(seen.Add))
            {
                walking.Enqueue(other);
            }
        }

        return pieces;
    }

    private static RuleResult JunctionsAtHeights(PipeWorld world, HashSet<string> fed)
    {
        HashSet<string> gas = PipeReach.CarryingGas(world);
        List<(string Junction, double Gap, int Branches)> gaps = [];
        foreach (BuildableDocument junction in world.Pieces.Values.Where(piece => piece.Kind == LogisticsKind.PipeJunction && !gas.Contains(piece.Id) && world.IsFed(piece.Id)))
        {
            List<double> tops =
            [
                .. world.Touching[junction.Id].Distinct()
                    .Where(branch => !world.ReachedWithoutPassing(branch, junction.Id).Overlaps(fed))
                    .Select(branch => Branch(world, branch, junction.Id).Max(PipeWorld.TopOf)),
            ];
            if (tops.Count >= 2)
            {
                gaps.Add((junction.Id, tops.Max() - tops.Min(), tops.Count));
            }
        }

        List<(string Junction, double Gap, int Branches)> wide = [.. gaps.Where(gap => gap.Gap >= 8).OrderByDescending(gap => gap.Gap)];
        return new RuleResult(
            "#105", "Junctions whose branches climb to different heights", wide.Count, "junctions (gap 8 m or more)",
            [.. wide.Select(gap => new Hit(gap.Junction, FormattableString.Invariant($"junction: {gap.Branches} branches leaving it, highest points {gap.Gap:0.0} m apart")))],
            [
                $"{gaps.Count} junctions on fed liquid networks with two or more branches fluid leaves by.",
                $"Gap 1 m or more: {gaps.Count(gap => gap.Gap >= 1)}; 10 m or more: {gaps.Count(gap => gap.Gap >= 10)}.",
            ]);
    }

    private static RuleResult Rule24And32(PipeWorld world, HashSet<string> fed)
    {
        List<(int Network, double Supply, string Trunk)> hits = [];
        int trees = 0;
        int fullTrees = 0;
        for (int index = 0; index < world.Networks.Count; index++)
        {
            IReadOnlySet<string> network = world.Networks[index];
            int links = (world.Snapshot.PipeLinks ?? []).Count(link => network.Contains(link.A));
            if (links != network.Count - 1)
            {
                continue;
            }

            trees++;
            string? fluid = world.FluidOf(network);
            if (fluid is not null && world.Gases.Contains(fluid))
            {
                continue;
            }

            double supply = world.SupplyOf(network);
            HashSet<string> inputPipes = [.. world.Inputs.Where(input => network.Contains(input.Pipe)).Select(input => input.Pipe)];
            HashSet<string> sources = [.. network.Where(fed.Contains)];
            if (supply < Mk2CapacityPerMinute - 0.01 || inputPipes.Count < 2 || sources.Count == 0)
            {
                continue;
            }

            fullTrees++;
            string? trunk = network
                .Where(id => PipeWorld.IsMk2Pipe(world.Pieces[id]) && !inputPipes.Contains(id))
                .FirstOrDefault(id => Separates(world, id, sources, inputPipes));
            if (trunk is not null)
            {
                hits.Add((index, supply, trunk));
            }
        }

        return new RuleResult(
            "24 + 32 (pp. 11, 13)", "A full pipe into a tree", hits.Count, "networks",
            [.. hits.Select(hit => new Hit(hit.Trunk, FormattableString.Invariant(
                $"{hit.Supply:0} m³/min of {world.Catalog.NameOf(world.FluidOf(world.Networks[hit.Network]))} through one Mk.2")))],
            [$"{trees} networks without a cycle; {fullTrees} of them carry a liquid fed 600 m³/min or more into two or more inputs."]);
    }

    private static bool Separates(PipeWorld world, string trunk, HashSet<string> sources, HashSet<string> inputs)
    {
        HashSet<string> reached = [];
        foreach (string source in sources.Where(source => source != trunk))
        {
            reached.UnionWith(world.ReachedWithoutPassing(source, trunk));
        }

        return !reached.Overlaps(inputs);
    }
}
