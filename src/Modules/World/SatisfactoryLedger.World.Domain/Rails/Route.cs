namespace SatisfactoryLedger.World.Domain.Rails;

public sealed record Route(IReadOnlyList<Leg> Legs, IReadOnlyList<UnpredictableLeg> Unpredictable);
