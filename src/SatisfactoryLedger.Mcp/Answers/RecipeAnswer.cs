namespace SatisfactoryLedger.Mcp.Answers;

internal sealed record RecipeAnswer(
    string Id, string Name, string Building, bool Alternate, IReadOnlyList<IngredientAnswer> Inputs, IReadOnlyList<IngredientAnswer> Outputs);
