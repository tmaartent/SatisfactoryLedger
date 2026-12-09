using SatisfactoryLedger.World.Domain.Pipes;

namespace SatisfactoryLedger.World.DesignRisks;

internal sealed record DesignRiskKindResponse(DesignRiskKind Kind, string Title, string Summary, string Pages, int Count, bool Checked, string? NotCheckedBecause);
