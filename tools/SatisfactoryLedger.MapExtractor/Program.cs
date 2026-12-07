using SatisfactoryLedger.MapExtractor;

string? game = Option("--game");
string? gameVersion = Option("--game-version");
string output = Option("--out") ?? "resource-nodes.json";
string? mapArtOutput = Option("--map-art");
string? iconsOutput = Option("--icons");

if (game is null || gameVersion is null)
{
    Console.Error.WriteLine("""
        Writes the resource node table (resource-nodes.json) from a Satisfactory install.

          --game <folder>          the game's install folder, e.g. "C:\Program Files (x86)\Steam\steamapps\common\Satisfactory"
          --game-version <label>   the game version the table belongs to, e.g. 1.2
          --out <file>             where to write the table (default: resource-nodes.json)
          --map-art <file>         also write the game's map picture there, e.g. map-art.json (the game's own art:
                                   keep it out of git; the Catalog imports it, see ADR-0020)
          --icons <file>           also write the game's icons there, e.g. icons.json (the game's own art too:
                                   keep it out of git; the Catalog imports it, see ADR-0032)
        """);
    return 1;
}

var map = new GameMap(game);
if (map.Problem() is { } problem)
{
    Console.Error.WriteLine(problem);
    return 2;
}

ResourceNodeTable table;
try
{
    table = ResourceNodeTable.Build(gameVersion, map.ResourceNodes());
}
catch (Exception e) when (e is InvalidDataException or NotSupportedException)
{
    Console.Error.WriteLine($"The game files can't be read into a node table: {e.Message}");
    return 2;
}

await File.WriteAllTextAsync(output, table.ToJson());
Console.WriteLine($"{table.Nodes.Count} resource nodes written to {Path.GetFullPath(output)}");
foreach (var group in table.Nodes.GroupBy(node => node.Purity).OrderBy(group => group.Key))
{
    Console.WriteLine($"  {group.Key}: {group.Count()}");
}

if (mapArtOutput is not null)
{
    MapArtTable art;
    try
    {
        art = MapArtTable.Build(gameVersion, map.MapCapture());
    }
    catch (InvalidDataException e)
    {
        Console.Error.WriteLine($"The game files can't be read into map art: {e.Message}");
        return 2;
    }

    await File.WriteAllTextAsync(mapArtOutput, art.ToJson());
    Console.WriteLine($"Map art of {art.Tiles.Count} tiles written to {Path.GetFullPath(mapArtOutput)}");
}

if (iconsOutput is not null)
{
    IconTable icons;
    try
    {
        string docs = await File.ReadAllTextAsync(Path.Combine(game, "CommunityResources", "Docs", "en-US.json"));
        icons = IconTable.Build(gameVersion, map.Icons(DocsIcons.Read(docs)));
    }
    catch (Exception e) when (e is InvalidDataException or IOException or System.Text.Json.JsonException)
    {
        Console.Error.WriteLine($"The game files can't be read into icons: {e.Message}");
        return 2;
    }

    await File.WriteAllTextAsync(iconsOutput, icons.ToJson());
    Console.WriteLine($"{icons.Icons.Count} icons written to {Path.GetFullPath(iconsOutput)}");
}

return 0;

string? Option(string name)
{
    int index = Array.IndexOf(args, name);
    return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
}
