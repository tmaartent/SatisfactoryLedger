using SatisfactoryLedger.Mcp.LedgerApi;

namespace SatisfactoryLedger.Mcp.Answers;

internal sealed record RisksNotChecked(string? Because, IReadOnlyList<KindNotChecked>? Kinds)
{
    public static RisksNotChecked? Of(IEnumerable<RiskKindResponse> kinds, string? because)
    {
        KindNotChecked[] notChecked =
        [
            .. kinds.SelectMany(kind => kind.NotCheckedBecause is { } why ? new[] { new KindNotChecked(kind.Kind, kind.Title, why) } : []),
        ];
        return because is null && notChecked.Length == 0 ? null : new RisksNotChecked(because, notChecked.Length == 0 ? null : notChecked);
    }
}
