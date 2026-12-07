using System.Text.Json;

namespace SatisfactoryLedger.Assistant.Explaining;

internal sealed record FactsResponse(string Tool, IReadOnlyDictionary<string, object?> Arguments, JsonElement Answer);
