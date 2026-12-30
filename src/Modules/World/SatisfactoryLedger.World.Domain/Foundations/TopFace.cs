namespace SatisfactoryLedger.World.Domain.Foundations;

internal sealed class TopFace
{
    private readonly Corner[] corners;

    private readonly double underside;

    private readonly double lowest;

    private readonly double highest;

    private TopFace(Corner[] corners, bool slopes, double middleOfThePiece)
    {
        this.corners = corners;
        underside = (2 * middleOfThePiece) - corners.Average(corner => corner.Z);
        lowest = corners.Min(corner => corner.Z);
        highest = corners.Max(corner => corner.Z);
        IsLevel = !slopes && highest - lowest <= Tolerance.Centimetres;
    }

    public bool IsLevel { get; }

    public IEnumerable<Edge> Sides => corners.Select((corner, side) => new Edge(corner, corners[(side + 1) % corners.Length]));

    public IReadOnlyList<Edge> Foot => At(lowest);

    public IReadOnlyList<Edge> Head => At(highest);

    public static TopFace Of(FoundationPiece piece)
    {
        (double x, double y, double z, double w) = piece.Rotation;
        double up = 1 - (2 * ((x * x) + (y * y)));
        bool upsideDown = up < 0;
        bool slopes = upsideDown ? piece.Top == FoundationTop.Flat && piece.Slope != FoundationSlope.None : piece.Top == FoundationTop.Sloped;
        double facingUp = (upsideDown ? -1 : 1) * piece.Height / 2;

        Corner At(int alongX, int alongY)
        {
            double height = slopes ? HeightOf(piece.Slope, alongX, alongY) * piece.Height / 2 : facingUp;
            return InTheWorld(piece, alongX * piece.SizeX / 2, alongY * piece.SizeY / 2, height);
        }

        return new TopFace([At(1, 1), At(-1, 1), At(-1, -1), At(1, -1)], slopes, piece.Z);
    }

    public SlabPart AsPartOfASlab() => new(new GroundCovered([.. corners.Select(corner => (corner.X, corner.Y))]), Middle().Z, underside);

    public LevelPlace Place()
    {
        LevelPlace alongX = new Edge(corners[1], corners[0]).Place();
        return alongX with { Middle = Middle(), HalfY = new Edge(corners[2], corners[1]).Place().HalfX };
    }

    private Corner Middle() =>
        new(corners.Average(corner => corner.X), corners.Average(corner => corner.Y), corners.Average(corner => corner.Z));

    private List<Edge> At(double height)
    {
        bool IsThere(Corner corner) => Math.Abs(corner.Z - height) <= Tolerance.Centimetres;
        List<Edge> sides = [.. Sides.Where(side => IsThere(side.From) && IsThere(side.To))];
        return sides.Count > 0 ? sides : [.. corners.Where(IsThere).Select(corner => new Edge(corner, corner))];
    }

    private static int HeightOf(FoundationSlope slope, int alongX, int alongY) => slope switch
    {
        FoundationSlope.DownTowardsX => -alongX,
        FoundationSlope.DownToTwoSides => alongX < 0 && alongY > 0 ? 1 : -1,
        FoundationSlope.DownToOneCorner => alongX < 0 && alongY < 0 ? -1 : 1,
        _ => 1,
    };

    private static Corner InTheWorld(FoundationPiece piece, double x, double y, double z)
    {
        (double qx, double qy, double qz, double qw) = piece.Rotation;
        (double cx, double cy, double cz) = (2 * ((qy * z) - (qz * y)), 2 * ((qz * x) - (qx * z)), 2 * ((qx * y) - (qy * x)));
        return new Corner(
            piece.X + x + (qw * cx) + (qy * cz) - (qz * cy),
            piece.Y + y + (qw * cy) + (qz * cx) - (qx * cz),
            piece.Z + z + (qw * cz) + (qx * cy) - (qy * cx));
    }
}
