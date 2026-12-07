using SatisfactoryLedger.World.Domain.Pipes;

namespace SatisfactoryLedger.World.DesignRisks;

/// <summary>A kind of design risk (#133), as the player reads it: no rule number, which the manual doesn't have.</summary>
/// <param name="Summary">What the Pipeline Manual says about it, in one line.</param>
/// <param name="Pages">Where in the Pipeline Manual: "pp. 5, 7".</param>
/// <param name="Count">How many design risks of this kind the snapshot has.</param>
/// <param name="Checked">False when the snapshot lacks the data to check it (from before version 16).</param>
internal sealed record DesignRiskKindResponse(DesignRiskKind Kind, string Title, string Summary, string Pages, int Count, bool Checked);
