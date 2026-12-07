namespace SatisfactoryLedger.World.Domain.Arrangement;

public sealed record GridRectangle
{
    public GridRectangle(int x, int y, int width, int depth)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(width, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(depth, 1);
        (X, Y, Width, Depth) = (x, y, width, depth);
    }

    public int X { get; }

    public int Y { get; }

    public int Width { get; }

    public int Depth { get; }

    public long DoubleCentreX => (2L * X) + Width;

    public long DoubleCentreY => (2L * Y) + Depth;

    public GridRectangle At(int x, int y) => new(x, y, Width, Depth);
}
