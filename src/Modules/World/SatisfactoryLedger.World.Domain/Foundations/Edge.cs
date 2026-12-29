namespace SatisfactoryLedger.World.Domain.Foundations;

internal readonly record struct Edge(Corner From, Corner To)
{
    public bool IsCorner => From == To;

    public Corner Middle => new((From.X + To.X) / 2, (From.Y + To.Y) / 2, (From.Z + To.Z) / 2);

    public LevelPlace Place()
    {
        (double x, double y) = (To.X - From.X, To.Y - From.Y);
        double length = Math.Sqrt((x * x) + (y * y));
        return length == 0
            ? new LevelPlace(Middle, 1, 0, 0, 0)
            : new LevelPlace(Middle, x / length, y / length, length / 2, 0);
    }
}
