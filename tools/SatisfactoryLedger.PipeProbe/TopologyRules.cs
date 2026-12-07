using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.PipeProbe;

/// <summary>The rules that go by how pieces are linked: 7, 14, 20, 21, 23, and 24 with 32.</summary>
internal static class TopologyRules
{
    /// <summary>Mk.2's capacity in m³/min: a pipe carrying this much is full (rules 24 and 32).</summary>
    private const double FullMk2 = 600;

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

    /// <summary>Rule 7: a fluid buffer on a network that carries a gas.</summary>
    private static RuleResult Rule7(PipeWorld world)
    {
        // A gas in any piece says the network carries one, as BR-A22 has it: the same networks the head lift leaves out.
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

    /// <summary>
    /// Rules 14 and 21: walking the links without passing the pump or valve, its outlet side reaches a fluid output and
    /// its inlet side none. Both sides reaching one (a loop, a two-way build) isn't flagged.
    /// </summary>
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

            bool outletFed = world.Side(outlet, piece.Id).Overlaps(fed);
            bool inletFed = world.Side(inlet, piece.Id).Overlaps(fed);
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

    /// <summary>
    /// Rule 20: fluid from an output must pass through one buffer (both ports linked) to reach another: every path
    /// between them goes through it. Not on a gas line, where rule 7 flags each buffer.
    /// </summary>
    private static RuleResult Rule20(PipeWorld world, HashSet<string> fed)
    {
        // A buffer on a gas line is rule 7's already (#133, 2026-12-07).
        HashSet<string> gas = PipeReach.CarryingGas(world);
        List<(string Through, string Behind)> hits = [];
        foreach (BuildableDocument buffer in world.Pieces.Values.Where(piece => piece.Kind == LogisticsKind.FluidBuffer && !gas.Contains(piece.Id)))
        {
            List<string> ports = [.. world.Touching[buffer.Id].Distinct()];
            if (ports.Count < 2)
            {
                continue;
            }

            IReadOnlySet<string> network = world.Networks[world.NetworkOf(buffer.Id)];
            List<HashSet<string>> sides = [.. ports.Select(port => world.Side(port, buffer.Id))];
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

    /// <summary>
    /// Rule 23: at a junction, of the branches fluid leaves by (those whose side reaches no output), some have a valve
    /// and others don't; or every one has a valve with a limit, and the limits add up to less than what the network's
    /// outputs put in. A limit is taken as the save stores it, in m³/min: its unit isn't checked yet.
    /// </summary>
    private static RuleResult Rule23(PipeWorld world, HashSet<string> fed)
    {
        List<(string Junction, string What)> hits = [];
        int withValve = 0;
        foreach (BuildableDocument junction in world.Pieces.Values.Where(piece => piece.Kind == LogisticsKind.PipeJunction))
        {
            List<string> leaving = [.. world.Touching[junction.Id].Distinct().Where(branch => !world.Side(branch, junction.Id).Overlaps(fed))];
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
                // The save stores a limit per second: 50 m³/min typed in the game is 0.833 (#131's test world).
                double limits = valves.Sum(valve => (double)valve!.FlowLimit!.Value) * 60;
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

    /// <summary>The valve on a branch before the next junction, buffer or end; null when none.</summary>
    private static BuildableDocument? ValveOn(PipeWorld world, string branch, string junction) =>
        Branch(world, branch, junction).FirstOrDefault(PipeWorld.IsValve);

    /// <summary>
    /// A branch from a junction: its pipes, pumps and valves up to the next junction, buffer or end, and that junction or
    /// buffer itself.
    /// </summary>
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

    /// <summary>
    /// For "Priority circuits" in the map's fog: junctions on a liquid network an output feeds whose branches fluid leaves
    /// by climb to different heights, each branch's highest point up to the next junction or buffer. A gap of 8 m or 10 m
    /// is the threshold the circuits' research left open; how many such junctions there are says whether a priority
    /// circuit the player meant can be told apart.
    /// </summary>
    private static RuleResult JunctionsAtHeights(PipeWorld world, HashSet<string> fed)
    {
        HashSet<string> gas = PipeReach.CarryingGas(world);
        List<(string Junction, double Gap, int Branches)> gaps = [];
        foreach (BuildableDocument junction in world.Pieces.Values.Where(piece => piece.Kind == LogisticsKind.PipeJunction && !gas.Contains(piece.Id) && world.IsFed(piece.Id)))
        {
            List<double> tops =
            [
                .. world.Touching[junction.Id].Distinct()
                    .Where(branch => !world.Side(branch, junction.Id).Overlaps(fed))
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

    /// <summary>
    /// Rules 24 and 32: a network with no cycle, fed with a full Mk.2's worth (600 m³/min) that reaches two or more
    /// inputs through one Mk.2 trunk: a piece every path from the outputs to the inputs passes. With one output, its own
    /// pipe is such a trunk.
    /// </summary>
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
                // Out of the map's scope: a gas's problems are capacity, which the trace covers.
                continue;
            }

            double supply = world.SupplyOf(network);
            HashSet<string> inputPipes = [.. world.Inputs.Where(input => network.Contains(input.Pipe)).Select(input => input.Pipe)];
            HashSet<string> sources = [.. network.Where(fed.Contains)];
            if (supply < FullMk2 - 0.01 || inputPipes.Count < 2 || sources.Count == 0)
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

    /// <summary>Whether every path from an output's pipe to an input's pipe passes <paramref name="trunk"/>.</summary>
    private static bool Separates(PipeWorld world, string trunk, HashSet<string> sources, HashSet<string> inputs)
    {
        HashSet<string> reached = [];
        foreach (string source in sources.Where(source => source != trunk))
        {
            reached.UnionWith(world.Side(source, trunk));
        }

        return !reached.Overlaps(inputs);
    }
}
