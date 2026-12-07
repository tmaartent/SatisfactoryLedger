namespace SatisfactoryLedger.World.Domain.Arrangement;

public sealed record ItemSupply(string Item, bool Pipe, double Capacity, IReadOnlyList<SupplyEnd> Sources, IReadOnlyList<SupplyEnd> Consumers);
