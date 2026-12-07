using System.Text.Json;

namespace SatisfactoryLedger.PipeProbe;

/// <summary>
/// PROTOTYPE, on the throwaway branch prototype/pipe-design-ui only: every hit as JSON, shaped like #133's design-risks
/// contract, for the Pipe design tab's UI variants to draw real data. `-- save.sav --json out.json`.
/// </summary>
internal static class PrototypeExport
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public static void Write(PipeWorld world, IEnumerable<RuleResult> results, string path)
    {
        var risks = results
            .Where(result => result.Rule is not ("#105" or "#107"))
            .SelectMany(result => result.Hits.Select(hit => Risk(world, result, hit)))
            .ToList();
        File.WriteAllText(path, JsonSerializer.Serialize(risks, Options));
        Console.WriteLine($"{risks.Count} design risks written to {path}");
    }

    private static object Risk(PipeWorld world, RuleResult result, Hit hit)
    {
        int index = world.NetworkOf(hit.Piece);
        IReadOnlySet<string> network = world.Networks[index];
        var at = world.ById[hit.Piece].Curve is { Count: > 0 } curve ? curve[curve.Count / 2].Location : world.ById[hit.Piece].Position;

        // The map draws pipes, not junctions or pumps: focus a pipe beside the piece when it isn't one.
        string focus = PipeWorld.IsSegment(world.Pieces[hit.Piece])
            ? hit.Piece
            : world.Touching[hit.Piece].FirstOrDefault(id => world.Pieces.TryGetValue(id, out var piece) && PipeWorld.IsSegment(piece)) ?? hit.Piece;
        var machines = world.Feeds.Where(feed => network.Contains(feed.Pipe)).Select(feed => (feed.Building, Role: "puts in"))
            .Concat(world.Inputs.Where(input => network.Contains(input.Pipe)).Select(input => (input.Building, Role: "takes")))
            .DistinctBy(machine => machine.Building)
            .Select(machine => new { id = machine.Building, name = world.Describe(machine.Building), className = world.ById[machine.Building].ClassName, role = machine.Role })
            .ToList();
        return new
        {
            rule = result.Rule.Split(' ')[0],
            pages = result.Rule.Contains('(') ? result.Rule[(result.Rule.IndexOf('(') + 1)..result.Rule.IndexOf(')')] : null,
            name = result.Name,
            piece = hit.Piece,
            pieceName = world.Describe(hit.Piece),
            focus,
            at = at is null ? null : new { x = at.X / 100, y = at.Y / 100, z = at.Z / 100 },
            network = index,
            fluid = world.FluidOf(network) is { } fluid ? world.Catalog.NameOf(fluid) : null,
            machines,
            nothingFeeds = !world.IsFed(hit.Piece),
            what = hit.What,
        };
    }
}
