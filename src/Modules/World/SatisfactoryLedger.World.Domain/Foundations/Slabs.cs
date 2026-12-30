namespace SatisfactoryLedger.World.Domain.Foundations;

public sealed record Slabs(IReadOnlyList<Slab> ByNumber, IReadOnlyList<int?> OfEachPiece)
{
    public static Slabs Of(IReadOnlyList<FoundationPiece> pieces)
    {
        var faces = new TopFaces(pieces);
        var level = new LevelFoundations(faces);
        int?[] slabs = [.. Enumerable.Range(0, pieces.Count).Select(level.SlabOf)];
        new RampsInARow(faces).GiveSlabs(level, slabs);
        return new Slabs(level.Slabs, slabs);
    }

    public IReadOnlyList<Guid?> OwnersAmong(IEnumerable<StandingMachine> machines) => new SlabOwners(ByNumber, machines).OfEachSlab();
}
