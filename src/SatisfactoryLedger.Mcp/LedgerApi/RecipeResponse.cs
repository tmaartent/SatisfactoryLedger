namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed record RecipeResponse(
    string Id, string Name, string BuildingId, bool IsAlternate, IReadOnlyList<IngredientResponse> Inputs, IReadOnlyList<IngredientResponse> Outputs);
