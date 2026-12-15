using SatisfactoryLedger.World.Results;

namespace SatisfactoryLedger.World.DesignRisks;

internal static class SnapshotDesignRisks
{
    internal static DesignRiskNumber NumberOf(Domain.Pipes.DesignRiskNumber number) => DesignRiskNumber.From(PipeResults.NumberOf(number));
}
