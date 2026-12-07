namespace SatisfactoryLedger.World.Domain.Flow.Objects;

public sealed record FlowMerger(BuildableId Id, Carries Carries = Carries.Anything, IReadOnlyList<int>? Priorities = null) : FlowNode(Id);