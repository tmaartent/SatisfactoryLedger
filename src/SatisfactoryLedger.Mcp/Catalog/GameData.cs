using ModelContextProtocol;

using SatisfactoryLedger.Mcp.LedgerApi;
using SatisfactoryLedger.Mcp.Names;

namespace SatisfactoryLedger.Mcp.Catalog;

internal sealed class GameData(IReadOnlyList<ItemResponse> items, IReadOnlyList<BuildableResponse> buildables, IReadOnlyList<RecipeResponse> recipes)
{
    private readonly Dictionary<string, string> _items = items.ToDictionary(item => item.Id, item => item.Name, StringComparer.Ordinal);
    private readonly Dictionary<string, string> _buildings = buildables.ToDictionary(building => building.Id, building => building.Name, StringComparer.Ordinal);
    private readonly Dictionary<string, string> _recipes = recipes.ToDictionary(recipe => recipe.Id, recipe => recipe.Name, StringComparer.Ordinal);

    public IReadOnlyList<ItemResponse> Items { get; } = items;

    public string Item(string id) => _items.GetValueOrDefault(id, id);

    public string Building(string id) => _buildings.GetValueOrDefault(id, id);

    public string? Recipe(string? id) => id is null ? null : _recipes.GetValueOrDefault(id, id);

    public IReadOnlySet<string> RecipesMaking(string itemId) =>
        recipes.Where(recipe => recipe.Outputs.Any(output => output.ItemId == itemId)).Select(recipe => recipe.Id).ToHashSet(StringComparer.Ordinal);

    public IReadOnlyList<ItemResponse> ItemsLike(string words) => NameSearch.Like(Items, item => item.Name, words);

    public ItemResponse FindItem(string name) => Find(Items, name, item => item.Id, item => item.Name, "item");

    public BuildableResponse FindBuilding(string name) => Find(buildables, name, building => building.Id, building => building.Name, "building");

    public RecipeResponse FindRecipe(BuildableResponse building, string name)
    {
        List<RecipeResponse> its = [.. recipes.Where(recipe => recipe.BuildingId == building.Id)];
        RecipeResponse? found = its.FirstOrDefault(recipe => string.Equals(recipe.Name, name.Trim(), StringComparison.OrdinalIgnoreCase) || recipe.Id == name.Trim());
        return found ?? throw new McpException(its.Count == 0
            ? $"The {building.Name} has no recipes."
            : $"The {building.Name} has no recipe \"{name.Trim()}\". Its recipes are: {string.Join(", ", its.Select(recipe => recipe.Name).Order(StringComparer.Ordinal))}.");
    }

    private static T Find<T>(IEnumerable<T> all, string asked, Func<T, string> id, Func<T, string> name, string what)
    {
        string wanted = asked.Trim();
        List<T> candidates = [.. all];
        T? exact = candidates.FirstOrDefault(c => string.Equals(name(c), wanted, StringComparison.OrdinalIgnoreCase) || id(c) == wanted);
        if (exact is not null)
        {
            return exact;
        }

        IReadOnlyList<T> like = NameSearch.Like(candidates, name, wanted);
        return like.Count switch
        {
            1 => like[0],
            0 => throw NameSearch.NoneCalled(candidates.Select(name), wanted, what),
            _ => throw NameSearch.SeveralCalled([.. like.Select(name)], wanted),
        };
    }
}
