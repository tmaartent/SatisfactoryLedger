namespace SatisfactoryLedger.World.Domain.Flow.Objects;

public sealed record Bottleneck(BuildableId Conduit, double Capacity, double Flow, double OfferedMore);