namespace SatisfactoryLedger.World.Domain.Foundations;

public static class Slabs
{
    public static IReadOnlyList<int?> Of(IReadOnlyList<FoundationPiece> pieces)
    {
        TopFace?[] faces = [.. pieces.Select(piece => piece.Top == FoundationTop.Neither ? null : TopFace.Of(piece))];
        double widestPiece = pieces.Select(WidestReachOf).DefaultIfEmpty().Max();
        var level = new LevelFoundations(faces, widestPiece);
        int?[] slabs = [.. Enumerable.Range(0, pieces.Count).Select(level.SlabOf)];
        new RampsInARow(faces, widestPiece).GiveSlabs(level, slabs);
        return slabs;
    }

    private static double WidestReachOf(FoundationPiece piece) =>
        Math.Sqrt((piece.SizeX * piece.SizeX) + (piece.SizeY * piece.SizeY) + (piece.Height * piece.Height));
}
