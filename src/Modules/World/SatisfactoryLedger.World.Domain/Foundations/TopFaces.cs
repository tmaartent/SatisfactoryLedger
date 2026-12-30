namespace SatisfactoryLedger.World.Domain.Foundations;

internal sealed class TopFaces
{
    private readonly TopFace?[] faces;

    private readonly double widestPiece;

    public TopFaces(IReadOnlyList<FoundationPiece> pieces)
    {
        faces = [.. pieces.Select(piece => piece.Top == FoundationTop.Neither ? null : TopFace.Of(piece))];
        widestPiece = pieces.Select(WidestReachOf).DefaultIfEmpty().Max();
        Level = [.. Enumerable.Range(0, faces.Length).Where(piece => faces[piece] is { IsLevel: true })];
        Sloping = [.. Enumerable.Range(0, faces.Length).Where(piece => faces[piece] is { IsLevel: false })];
    }

    public int Count => faces.Length;

    public IReadOnlyList<int> Level { get; }

    public IReadOnlyList<int> Sloping { get; }

    public TopFace this[int piece] => faces[piece] ?? throw new ArgumentException($"Piece {piece} has no top to stand on", nameof(piece));

    public PlacesNearby NoPlacesYet() => new(widestPiece);

    private static double WidestReachOf(FoundationPiece piece) =>
        Math.Sqrt((piece.SizeX * piece.SizeX) + (piece.SizeY * piece.SizeY) + (piece.Height * piece.Height));
}
