namespace SatisfactoryLedger.World.Domain.Foundations;

public sealed record Floor(double Height, double Underside, IReadOnlyList<int> Slabs, IReadOnlyList<BuildableId> Buildings);
