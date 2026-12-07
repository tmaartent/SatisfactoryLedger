namespace SatisfactoryLedger.World.Domain.Flow.Objects;

public sealed record FlowConduit(BuildableId Id, double Capacity, Carries Carries = Carries.Anything) : FlowNode(Id);