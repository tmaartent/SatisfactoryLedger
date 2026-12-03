using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.PipeProbe;

/// <summary>
/// A look at the networks themselves, beside the rules: one line per network (<c>--networks</c>), or every piece and
/// building of the networks a sign names (<c>--network "18 right"</c>). It answers "did I build it right?" on the test
/// world without a throwaway diagnostic.
/// </summary>
internal static class NetworkReport
{
    /// <summary>One line per network: its sign, where it is, its fluid, what feeds it and what it feeds, its pieces.</summary>
    public static void List(PipeWorld world)
    {
        for (int index = 0; index < world.Networks.Count; index++)
        {
            IReadOnlySet<string> network = world.Networks[index];
            string pieces = string.Join(", ", network.Select(id => world.Catalog.NameOf(world.Pieces[id].ClassName))
                .GroupBy(name => name).Select(group => $"{group.Count()} {group.Key}"));
            Console.WriteLine($"- network {index} \"{world.LabelOf(index)}\" at {world.Where(network.First())}: {FluidName(world, network)}, "
                + $"{world.Feeds.Count(feed => network.Contains(feed.Pipe))} feeds, {world.Inputs.Count(input => network.Contains(input.Pipe))} inputs; {pieces}");
        }
    }

    /// <summary>Every network whose sign contains <paramref name="sign"/>, ignoring case, in full.</summary>
    public static int Show(PipeWorld world, string sign)
    {
        List<int> matches = [.. Enumerable.Range(0, world.Networks.Count).Where(index => world.LabelOf(index)?.Contains(sign, StringComparison.OrdinalIgnoreCase) == true)];
        if (matches.Count == 0)
        {
            Console.WriteLine($"No network has a sign containing \"{sign}\" within 25 m. Run --networks to see them all.");
            return 1;
        }

        foreach (int index in matches)
        {
            Show(world, index);
        }

        return 0;
    }

    private static void Show(PipeWorld world, int index)
    {
        IReadOnlySet<string> network = world.Networks[index];
        Console.WriteLine();
        Console.WriteLine($"## Network {index} \"{world.LabelOf(index)}\": {FluidName(world, network)}{(world.IsFed(network.First()) ? string.Empty : ", nothing feeds it")}");
        Console.WriteLine();
        foreach ((string building, string role) in world.Feeds.Where(feed => network.Contains(feed.Pipe)).Select(feed => (feed.Building, "puts in"))
            .Concat(world.Inputs.Where(input => network.Contains(input.Pipe)).Select(input => (input.Building, "takes from")))
            .Distinct())
        {
            BuildableDocument machine = world.ById[building];
            Console.WriteLine(FormattableString.Invariant($"- {role} it: {world.Describe(building)} at {world.Where(building)}, clock {machine.ClockPercent ?? 100:0.##} %; ")
                + $"makes {Rates(world, world.OutputRates(building))}; takes {Rates(world, world.InputRates(building))}; "
                + $"holds in {Amounts(world, machine.InputContents)}, out {Amounts(world, machine.OutputContents)}");
        }

        foreach (string id in network.Where(id => !PipeWorld.IsSegment(world.Pieces[id])))
        {
            BuildableDocument piece = world.Pieces[id];
            double centre = PipeWorld.TopOf(piece);
            string fill = world.FillOf(piece) is { } share ? FormattableString.Invariant($", {share:P0} full") : string.Empty;
            Console.WriteLine($"- {world.Describe(id)} at {world.Where(id)}, {world.Height(id, centre)}{fill}{Direction(world, piece)}");
            foreach (string arm in world.Touching[id].Where(touching => world.Pieces.TryGetValue(touching, out BuildableDocument? segment) && PipeWorld.IsSegment(segment)))
            {
                HashSet<string> side = world.Side(arm, id);
                Console.WriteLine(FormattableString.Invariant(
                    $"  - a pipe {world.EndBeside(arm, id) - centre:+0.00;-0.00;0.00} m from its centre, towards: {Ends(world, side)}"));
            }
        }

        foreach (string id in network.Where(id => PipeWorld.IsSegment(world.Pieces[id])))
        {
            BuildableDocument pipe = world.Pieces[id];
            Console.WriteLine($"- {world.Catalog.NameOf(pipe.ClassName)} at {world.Where(id)}: ends {world.Height(id, pipe.Curve![0].Location.Z / PipeWorld.CentimetresPerMetre)} and "
                + $"{world.Height(id, pipe.Curve[^1].Location.Z / PipeWorld.CentimetresPerMetre)}, lowest {world.Height(id, PipeWorld.BottomOf(pipe))}, highest {world.Height(id, PipeWorld.TopOf(pipe))}; holds {Amounts(world, pipe.Contents)}");
        }
    }

    /// <summary>What lies beyond one arm of a piece: the buildings that put fluid in and take it out on that side.</summary>
    private static string Ends(PipeWorld world, HashSet<string> side)
    {
        List<string> ends =
        [
            .. world.Feeds.Where(feed => side.Contains(feed.Pipe)).Select(feed => $"{world.Describe(feed.Building)} (puts in)"),
            .. world.Inputs.Where(input => side.Contains(input.Pipe)).Select(input => $"{world.Describe(input.Building)} (takes)"),
        ];
        return ends.Count == 0 ? "nothing (an open end)" : string.Join("; ", ends.Distinct());
    }

    /// <summary>Which way a pump or valve points, a pump's power line and a valve's limit.</summary>
    private static string Direction(PipeWorld world, BuildableDocument piece)
    {
        string towards = (PipeWorld.IsPump(piece) || PipeWorld.IsValve(piece)) && piece.PumpsInto is { } into
            ? $", points towards {Ends(world, world.Side(into, piece.Id))}"
            : string.Empty;
        string power = PipeWorld.IsPump(piece)
            ? $", power line {piece.HasPowerConnection switch { true => "wired", false => "none", null => "unknown" }}"
            : string.Empty;

        // The save stores a limit per second (#131's test world).
        string limit = piece.FlowLimit is { } perSecond ? FormattableString.Invariant($", limit {perSecond * 60:0.#} m³/min") : string.Empty;
        return towards + power + limit;
    }

    private static string FluidName(PipeWorld world, IReadOnlySet<string> network) =>
        world.FluidOf(network) is { } fluid ? world.Catalog.NameOf(fluid) : "no fluid known";

    private static string Rates(PipeWorld world, IReadOnlyDictionary<string, double> rates) =>
        rates.Count == 0 ? "nothing" : string.Join(", ", rates.Select(rate => FormattableString.Invariant($"{rate.Value:0.#} {world.Catalog.NameOf(rate.Key)}/min")));

    private static string Amounts(PipeWorld world, IReadOnlyDictionary<string, decimal>? amounts) =>
        amounts is not { Count: > 0 } ? "nothing" : string.Join(", ", amounts.Select(amount => FormattableString.Invariant($"{amount.Value:0.#} {world.Catalog.NameOf(amount.Key)}")));
}
