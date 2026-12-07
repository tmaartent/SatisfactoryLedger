namespace SatisfactoryLedger.World.Domain.Pipes;

/// <summary>The design risks of a world's pipe networks (#133), and the kinds the snapshot lacks the data to check.</summary>
/// <param name="Unchecked">Kinds left out: a snapshot from before version 16 doesn't say whether a pump has power.</param>
public sealed record DesignRiskReport(IReadOnlyList<DesignRisk> Risks, IReadOnlySet<DesignRiskKind> Unchecked);
