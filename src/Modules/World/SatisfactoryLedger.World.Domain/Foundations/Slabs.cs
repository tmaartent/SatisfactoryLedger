namespace SatisfactoryLedger.World.Domain.Foundations;

public sealed class Slabs
{
    private readonly Lazy<PartsByGround> parts;

    private Slabs(IReadOnlyList<Slab> byNumber, IReadOnlyList<int?> ofEachPiece)
    {
        ByNumber = byNumber;
        OfEachPiece = ofEachPiece;
        parts = new Lazy<PartsByGround>(() => new PartsByGround(byNumber));
    }

    public IReadOnlyList<Slab> ByNumber { get; }

    public IReadOnlyList<int?> OfEachPiece { get; }

    public static Slabs Of(IReadOnlyList<FoundationPiece> pieces)
    {
        var faces = new TopFaces(pieces);
        var level = new LevelFoundations(faces);
        int?[] slabs = [.. Enumerable.Range(0, pieces.Count).Select(level.SlabOf)];
        new RampsInARow(faces).GiveSlabs(level, slabs);
        return new Slabs(level.Slabs, slabs);
    }

    public IReadOnlyList<Guid?> OwnersAmong(IEnumerable<StandingMachine> machines) => new SlabOwners(ByNumber, parts.Value, machines).OfEachSlab();

    public FloorsOfAFactory FloorsOf(FactoryInPlace factory) =>
        factory.Machines.Count == 0 ? FloorsOfAFactory.None : new SlabsInAFactory(ByNumber, parts.Value, factory).Floors();
}
