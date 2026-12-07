namespace SatisfactoryLedger.World.Contracts.Arrangement;

public sealed record ItemSupplyDocument(
    string Item, bool Pipe, double Capacity, IReadOnlyList<SupplyEndDocument> Sources, IReadOnlyList<SupplyEndDocument> Consumers);
