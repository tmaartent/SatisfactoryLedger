namespace SatisfactoryLedger.World.Domain.Flow.Objects;

public sealed record FlowSplitter(BuildableId Id, Carries Carries = Carries.Anything, IReadOnlyList<SortRule>? Rules = null) : FlowNode(Id);