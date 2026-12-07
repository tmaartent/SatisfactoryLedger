namespace SatisfactoryLedger.World.Domain.Flow.Objects;

public sealed record FlowProvider(BuildableId Id, ItemId Item, double Offer) : FlowNode(Id);