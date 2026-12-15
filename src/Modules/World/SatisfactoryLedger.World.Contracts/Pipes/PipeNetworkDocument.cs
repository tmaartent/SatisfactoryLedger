namespace SatisfactoryLedger.World.Contracts.Pipes;

public sealed record PipeNetworkDocument(IReadOnlyList<string> Pieces, bool IsGasLine);
