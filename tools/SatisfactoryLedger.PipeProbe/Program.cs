using SatisfactoryLedger.World.SaveFile;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.PipeProbe;

/// <summary>
/// The pipe design probe (issue #105), run by hand: dotnet run --project tools/SatisfactoryLedger.PipeProbe -- save.sav
/// [samples]. It reads the save as an import does, runs each Pipeline Manual rule chosen for the first spec, and prints
/// in Markdown how often each hits, with up to <c>samples</c> places (default 5) to check in the game.
/// </summary>
internal static class Program
{
    public static int Main(string[] args)
    {
        if (args is not [string save, ..] || !File.Exists(save) || (args.Length > 1 && !int.TryParse(args[1], out _)))
        {
            Console.WriteLine("Usage: dotnet run --project tools/SatisfactoryLedger.PipeProbe -- <save.sav> [samples per rule, default 5]");
            return args is ["-h"] or ["--help"] ? 0 : 2;
        }

        int samples = args.Length > 1 ? int.Parse(args[1], System.Globalization.CultureInfo.InvariantCulture) : 5;
        string fixtures = Path.Combine(AppContext.BaseDirectory, "Fixtures");
        ProbeCatalog catalog = ProbeCatalog.Load(Path.Combine(fixtures, "en-US.json"), Path.Combine(fixtures, "resource-nodes.json"));
        SavedWorld saved;
        using (FileStream file = File.OpenRead(save))
        {
            saved = SaveFileReader.Read(file);
        }

        // Through JSON, as the app stores and reads it back.
        SnapshotDocument snapshot = SnapshotDocument.FromJson(SnapshotDocument.Create(saved, catalog.Copy).ToJson());
        var world = new PipeWorld(snapshot, catalog, saved.Signs);

        Console.WriteLine($"# Pipe design probe: {Path.GetFileName(save)}");
        Console.WriteLine();
        Console.WriteLine($"{saved.Info.SessionName}, saved {saved.Info.SavedAtUtc:yyyy-MM-dd HH:mm} UTC. {world.Networks.Count} pipe networks, "
            + $"{world.Pieces.Count} pieces, {world.Feeds.Count} fluid outputs and {world.Inputs.Count} inputs on pipes. "
            + "Positions in metres (x, y, z), as the game's map shows them; heights in a rule are above the lowest fluid output's pipe end in that network, where a head lift starts from. "
            + "A network is named by the sign nearest it, within 25 m.");
        IEnumerable<RuleResult> results = HeadLiftRules.Run(world).Concat(TopologyRules.Run(world)).Concat(FlowRules.Run(world));
        foreach (RuleResult result in results.OrderBy(result => RuleOrder(result.Rule)))
        {
            Console.WriteLine();
            Console.WriteLine($"## Rule {result.Rule}: {result.Name}: {result.Count} {result.Unit}");
            Console.WriteLine();
            foreach (string note in result.Notes)
            {
                Console.WriteLine($"- {note}");
            }

            int unfed = result.Hits.Count(hit => !world.IsFed(hit.Piece));
            if (unfed > 0)
            {
                Console.WriteLine($"- Of the hits, {unfed} are in a network no fluid output feeds.");
            }

            foreach (Hit hit in result.Hits.Take(samples))
            {
                string fed = world.IsFed(hit.Piece) ? string.Empty : ", nothing feeds it";
                int network = world.NetworkOf(hit.Piece);
                string label = world.LabelOf(network) is { } sign ? $" \"{sign}\"" : string.Empty;
                Console.WriteLine($"  - {world.Where(hit.Piece)} network {network}{label}{fed}: {hit.What}");
            }
        }

        return 0;
    }

    /// <summary>The rules in the manual's order, the extra count last.</summary>
    private static int RuleOrder(string rule) =>
        int.TryParse(rule.Split(' ')[0], System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int number) ? number : int.MaxValue;
}
