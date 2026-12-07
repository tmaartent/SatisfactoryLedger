namespace SatisfactoryLedger.World.Domain.Pipes;

public sealed record DesignRiskReport(IReadOnlyList<DesignRisk> Risks, IReadOnlySet<DesignRiskKind> Unchecked);
