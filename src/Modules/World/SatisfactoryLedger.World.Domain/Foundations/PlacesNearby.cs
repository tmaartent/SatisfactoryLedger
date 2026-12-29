namespace SatisfactoryLedger.World.Domain.Foundations;

internal sealed class PlacesNearby
{
    private const double StepInHeight = 50;

    private const double SlackInHeight = 2 * Tolerance.Centimetres;

    private readonly Dictionary<(int X, int Y, int Z), List<int>> piecesIn = [];

    private readonly double step;

    public PlacesNearby(double widestPiece) => step = widestPiece + SlackInHeight;

    public void Add(int piece, Corner middle)
    {
        (int, int, int) cell = (CellOf(middle.X, step), CellOf(middle.Y, step), CellOf(middle.Z, StepInHeight));
        if (!piecesIn.TryGetValue(cell, out List<int>? pieces))
        {
            piecesIn[cell] = pieces = [];
        }

        pieces.Add(piece);
    }

    public IEnumerable<int> Near(Corner middle)
    {
        (int x, int y) = (CellOf(middle.X, step), CellOf(middle.Y, step));
        for (int z = CellOf(middle.Z - SlackInHeight, StepInHeight); z <= CellOf(middle.Z + SlackInHeight, StepInHeight); z++)
        {
            for (int beside = 0; beside < 9; beside++)
            {
                if (piecesIn.TryGetValue((x + (beside % 3) - 1, y + (beside / 3) - 1, z), out List<int>? pieces))
                {
                    foreach (int piece in pieces)
                    {
                        yield return piece;
                    }
                }
            }
        }
    }

    private static int CellOf(double place, double step) => (int)Math.Floor(place / step);
}
