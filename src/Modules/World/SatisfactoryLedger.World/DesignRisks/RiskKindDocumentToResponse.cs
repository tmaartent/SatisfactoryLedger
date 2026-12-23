using SatisfactoryLedger.World.Contracts.Risks;

namespace SatisfactoryLedger.World.DesignRisks;

internal static class RiskKindDocumentToResponse
{
    public static RiskKindResponse<TKind, TOrder> ToResponse<TKind, TOrder>(this RiskKindDocument<TKind, TOrder> kind)
        where TKind : struct, Enum
        where TOrder : struct, Enum =>
        new(kind.Kind, kind.Title, kind.Summary, kind.Source, kind.SourceUrl, kind.Order, kind.Count, kind.NotCheckedBecause);
}
