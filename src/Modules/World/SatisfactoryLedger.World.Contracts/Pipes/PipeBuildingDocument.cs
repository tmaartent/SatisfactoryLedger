namespace SatisfactoryLedger.World.Contracts.Pipes;

public sealed record PipeBuildingDocument(string Id, string ClassName, string? Recipe = null);
