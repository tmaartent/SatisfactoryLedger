namespace SatisfactoryLedger.World.Domain.Flow.Objects;

public sealed record FlowPart(IReadOnlyList<BuildableId> Buildables, bool Settled, int Sweeps);