namespace SatisfactoryLedger.World.Domain.Foundations;

public sealed record Slabs(IReadOnlyList<int?> OfEachPiece, IReadOnlyList<double> Tops)
{
    public static Slabs Of(IReadOnlyList<FoundationPiece> pieces)
    {
        var faces = new TopFaces(pieces);
        var level = new LevelFoundations(faces);
        int?[] slabs = [.. Enumerable.Range(0, pieces.Count).Select(level.SlabOf)];
        new RampsInARow(faces).GiveSlabs(level, slabs);
        return new Slabs(slabs, level.Tops);
    }
}
