using SatisfactoryLedger.Catalog.GameData.DocsFile;
using SatisfactoryLedger.Catalog.GameData.Translator;

namespace SatisfactoryLedger.Assistant.Evals.Cases;

/// <summary>
/// The in-game names of items, buildables and recipes, as the Catalog reads them from the game's Docs file: its own
/// parser and translator, over the Docs file the Catalog's tests use (<c>en-US.json</c>, linked beside the tool). The
/// MCP server reads these names from the API; for the cases, <see cref="CaseLedger"/> answers with them. Read once,
/// the first time a name is asked: the file is some 10 MB.
/// </summary>
internal sealed class GameNames
{
    private static readonly Lazy<GameNames> FromDocs = new(Read);

    private GameNames(IReadOnlyDictionary<string, string> items, IReadOnlyDictionary<string, string> buildables, IReadOnlyDictionary<string, string> recipes)
    {
        Items = items;
        Buildables = buildables;
        Recipes = recipes;
    }

    public static GameNames Docs => FromDocs.Value;

    /// <summary>Each item's name, by its class name.</summary>
    public IReadOnlyDictionary<string, string> Items { get; }

    /// <summary>Each buildable's name, by its class name: machines, logistics and the rest.</summary>
    public IReadOnlyDictionary<string, string> Buildables { get; }

    /// <summary>Each recipe's name, by its class name.</summary>
    public IReadOnlyDictionary<string, string> Recipes { get; }

    private static GameNames Read()
    {
        using FileStream file = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Fixtures", "en-US.json"));
        var groups = SatisfactoryImporter.Import(file).GetAwaiter().GetResult();
        return new GameNames(
            SatisfactoryTranslator.TranslateToItems(groups).ToDictionary(item => item.Id.Id, item => item.Name, StringComparer.Ordinal),
            SatisfactoryTranslator.TranslateToBuildables(groups).ToDictionary(buildable => buildable.Id.Id, buildable => buildable.Name, StringComparer.Ordinal),
            SatisfactoryTranslator.TranslateToRecipes(groups).ToDictionary(recipe => recipe.Id.Id, recipe => recipe.Name, StringComparer.Ordinal));
    }
}
