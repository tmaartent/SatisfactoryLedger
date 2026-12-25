using SatisfactoryLedger.World.Contracts.Risks;

namespace SatisfactoryLedger.World.DesignRisks;

internal sealed record DesignRiskNumber(string Name, double Value, string? Unit)
{
    public static DesignRiskNumber From(DesignRiskNumberDocument number) => new(number.Name, number.Value, number.Unit);
}
