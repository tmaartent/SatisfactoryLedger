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
    }

    /// <summary>Rule 7: a fluid buffer on a network that carries a gas.</summary>
    private static RuleResult Rule7(PipeWorld world)
    {
        List<(int Network, string Gas, List<string> Buffers)> hits = [];
        for (int index = 0; index < world.Networks.Count; index++)
        {
            IReadOnlySet<string> network = world.Networks[index];
            List<string> buffers = [.. network.Where(id => world.Pieces[id].Kind == LogisticsKind.FluidBuffer)];
            if (buffers.Count > 0 && world.FluidOf(network) is { } fluid && world.Gases.Contains(fluid))
            {
                hits.Add((index, fluid, buffers));
            }
        }

        int gasNetworks = world.Networks.Count(network => world.FluidOf(network) is { } fluid && world.Gases.Contains(fluid));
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
    /// between them goes through it.
    /// </summary>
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
    /// and others don't. The other half, limits that add up to less than what comes in, needs a valve with a limit.
    /// </summary>
    private static RuleResult Rule23(PipeWorld world, HashSet<string> fed)
    {
        List<(string Junction, int Valved, int Open)> hits = [];
        int withValve = 0;
        foreach (BuildableDocument junction in world.Pieces.Values.Where(piece => piece.Kind == LogisticsKind.PipeJunction))
        {
            List<string> leaving = [.. world.Touching[junction.Id].Distinct().Where(branch => !world.Side(branch, junction.Id).Overlaps(fed))];
            List<bool> valved = [.. leaving.Select(branch => HasValve(world, branch, junction.Id))];
            if (valved.Any(has => has))
            {
                withValve++;
            }

            if (valved.Any(has => has) && valved.Any(has => !has))
            {
                hits.Add((junction.Id, valved.Count(has => has), valved.Count(has => !has)));
            }
        }

        int limited = world.Pieces.Values.Count(piece => PipeWorld.IsValve(piece) && piece.FlowLimit is not null);
        return new RuleResult(
            "23 (p. 10)", "An unlimited branch at a junction", hits.Count, "junctions",
            [.. hits.Select(hit => new Hit(hit.Junction, $"junction: {hit.Valved} branches with a valve, {hit.Open} without"))],
            [$"{withValve} junctions with a valve on a branch leaving them; {limited} valves have a limit set, so the limits' sum can't hit."]);
    }

    /// <summary>Whether a branch has a valve before the next junction, buffer or end: walking pipes, pumps and valves only.</summary>
    private static bool HasValve(PipeWorld world, string branch, string junction)
    {
        HashSet<string> seen = new(StringComparer.Ordinal) { junction, branch };
        Queue<string> walking = new([branch]);
        while (walking.TryDequeue(out string? next))
        {
            BuildableDocument piece = world.Pieces[next];
            if (PipeWorld.IsValve(piece))
            {
                return true;
            }

            if (piece.Kind != LogisticsKind.Pipe)
            {
                continue;
            }

            foreach (string other in world.Touching[next].Where(seen.Add))
            {
                walking.Enqueue(other);
            }
        }

        return false;
    }

    /// <summary>
    /// Rules 24 and 32: a network with no cycle, fed with a full Mk.2's worth (600 m³/min) that reaches two or more
    /// inputs through one Mk.2 trunk: a piece every path from the outputs to the inputs passes.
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

            double supply = world.Feeds.Where(feed => network.Contains(feed.Pipe))
                .Select(feed => feed.Building).Distinct()
                .Sum(building => fluid is null ? 0 : world.OutputRates(building).GetValueOrDefault(fluid));
            HashSet<string> inputPipes = [.. world.Inputs.Where(input => network.Contains(input.Pipe)).Select(input => input.Pipe)];
            HashSet<string> sources = [.. network.Where(fed.Contains)];
            if (supply < FullMk2 - 0.01 || inputPipes.Count < 2 || sources.Count == 0)
            {
                continue;
            }

            fullTrees++;
            string? trunk = network
                .Where(id => PipeWorld.IsMk2Pipe(world.Pieces[id]) && !sources.Contains(id) && !inputPipes.Contains(id))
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
        foreach (string source in sources)
        {
            reached.UnionWith(world.Side(source, trunk));
        }

        return !reached.Overlaps(inputs);
    }
}
