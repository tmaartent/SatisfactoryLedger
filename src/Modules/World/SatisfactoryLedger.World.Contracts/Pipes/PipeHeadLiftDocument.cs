namespace SatisfactoryLedger.World.Contracts.Pipes;

public sealed record PipeHeadLiftDocument(string Pipe, HeadLiftStatus Status, double Metres);
