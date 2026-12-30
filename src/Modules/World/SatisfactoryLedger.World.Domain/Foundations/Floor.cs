namespace SatisfactoryLedger.World.Domain.Foundations;

public sealed record Floor(double Height, IReadOnlyList<int> Slabs, IReadOnlyList<BuildableId> Buildings);
