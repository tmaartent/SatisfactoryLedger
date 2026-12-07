using SatisfactoryLedger.Catalog.GameData.DocsFile;
using SatisfactoryLedger.Catalog.GameData.Translator;

namespace SatisfactoryLedger.Assistant.Evals.Cases;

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

    public IReadOnlyDictionary<string, string> Items { get; }

    public IReadOnlyDictionary<string, string> Buildables { get; }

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
