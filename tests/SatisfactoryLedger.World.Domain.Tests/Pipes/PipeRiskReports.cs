using SatisfactoryLedger.World.Domain.Pipes;
using SatisfactoryLedger.World.Domain.Risks;

namespace SatisfactoryLedger.World.Domain.Tests.Pipes;

internal static class PipeRiskReports
{
    public static RiskKindCount<DesignRiskKind> KindOf(this RiskReport<DesignRiskKind, DesignRisk> report, DesignRiskKind kind) =>
        report.Kinds.Single(entry => entry.Kind == kind);
}
