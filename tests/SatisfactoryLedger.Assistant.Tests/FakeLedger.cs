using ModelContextProtocol;

namespace SatisfactoryLedger.Assistant.Tests;

internal sealed class FakeLedger
{
    private readonly Dictionary<string, string> _answers = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _errors = new(StringComparer.Ordinal);

    public List<(string Tool, string Building, string? Recipe, string? SnapshotId)> Asked { get; } = [];

    public FakeLedger Answer(string tool, string json)
    {
        string? misfit = RealLedgerTools.Misfit(tool, json);
        if (misfit is not null)
        {
            throw new InvalidOperationException(misfit);
        }

        _answers[tool] = json;
        return this;
    }

    public FakeLedger Fail(string tool, string message)
    {
        _errors[tool] = message;
        return this;
    }

    public string Respond(string tool, string building, string? recipe, string? snapshotId)
    {
        Asked.Add((tool, building, recipe, snapshotId));
        return _errors.TryGetValue(tool, out string? error) ? throw new McpException(error) : _answers[tool];
    }
}
