namespace SatisfactoryLedger.World.Contracts.Arrangement;

public sealed record BeltLoadDocument(string Item, double PerMinute, bool Pipe, bool Injection = false, bool Overflow = false);
