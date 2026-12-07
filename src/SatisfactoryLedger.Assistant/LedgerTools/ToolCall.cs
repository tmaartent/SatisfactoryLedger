using System.Text.Json;

namespace SatisfactoryLedger.Assistant.LedgerTools;

internal sealed record ToolCall(string Tool, string Description, IReadOnlyDictionary<string, object?> Arguments, JsonElement Answer);
