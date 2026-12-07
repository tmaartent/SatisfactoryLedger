namespace SatisfactoryLedger.World.Domain.Flow.Objects;

public sealed record NetworkPart(FlowNetwork Network, IReadOnlyList<int> Edges);
