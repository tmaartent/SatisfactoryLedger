using SatisfactoryLedger.World.SaveFile;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.PipeProbe;

/// <summary>
/// The pipe design probe (issue #105), run by hand: dotnet run --project tools/SatisfactoryLedger.PipeProbe -- save.sav
/// [samples]. It reads the save as an import does, runs each Pipeline Manual rule chosen for the first spec, and prints
/// in Markdown how often each hits, with up to <c>samples</c> places (default 5) to check in the game. With
/// <c>--networks</c> or <c>--network "<sign text>"</c> it shows the networks themselves instead (<see cref="NetworkReport"/>).
/// </summary>
internal static class Program
{
    public static int Main(string[] args)
    {
        bool valid = args switch
        {
            [string _] or [string _, "--networks"] or [string _, "--network", string _] or [string _, "--json", string _] => true,
            [string _, string count] => int.TryParse(count, out _),
            _ => false,
        };
        if (!valid || !File.Exists(args[0]))
        {
            Console.WriteLine("Usage: dotnet run --project tools/SatisfactoryLedger.PipeProbe -- <save.sav> [samples per rule, default 5]");
            Console.WriteLine("       ... -- <save.sav> --networks              one line per network, named by its sign");
            Console.WriteLine("       ... -- <save.sav> --network \"<sign text>\"  every piece and machine of the networks that sign names");
            return args is ["-h"] or ["--help"] ? 0 : 2;
        }

        string save = args[0];
        int samples = args is [_, string number] && int.TryParse(number, out int parsed) ? parsed : 5;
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
        switch (args)
        {
            case [_, "--networks"]:
                NetworkReport.List(world);
                return 0;
            case [_, "--network", string sign]:
                return NetworkReport.Show(world, sign);
        }

        Console.WriteLine($"# Pipe design probe: {Path.GetFileName(save)}");
        Console.WriteLine();
        Console.WriteLine($"{saved.Info.SessionName}, saved {saved.Info.SavedAtUtc:yyyy-MM-dd HH:mm} UTC. {world.Networks.Count} pipe networks, "
            + $"{world.Pieces.Count} pieces, {world.Feeds.Count} fluid outputs and {world.Inputs.Count} inputs on pipes. "
            + "Positions in metres (x, y, z), as the game's map shows them; heights in a rule are above the lowest fluid output's pipe end in that network, where a head lift starts from. "
            + "A network is named by the sign nearest it, within 25 m.");
        IEnumerable<RuleResult> results = HeadLiftRules.Run(world).Concat(TopologyRules.Run(world)).Concat(FlowRules.Run(world));
        if (args is [_, "--json", string json])
        {
            PrototypeExport.Write(world, results.ToList(), json);
            return 0;
        }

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
