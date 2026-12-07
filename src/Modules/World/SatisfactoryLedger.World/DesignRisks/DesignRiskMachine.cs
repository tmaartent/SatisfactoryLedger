namespace SatisfactoryLedger.World.DesignRisks;

/// <summary>A building on a design risk's network: its class, and its recipe when it has one.</summary>
internal sealed record DesignRiskMachine(string Id, string ClassName, string? Recipe);
