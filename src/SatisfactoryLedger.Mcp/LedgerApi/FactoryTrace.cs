using System.Text.Json;

namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed record FactoryTrace(string FactoryId, string Name, bool Traceable, IReadOnlyList<JsonElement> Machines);
