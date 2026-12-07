namespace SatisfactoryLedger.World.Domain.Arrangement;

public sealed record SupplyLeg(
    string From, string To, string Item, bool Pipe, double PerMinute, bool Injection, bool Overflow = false, int? Onto = null, int? Off = null);
