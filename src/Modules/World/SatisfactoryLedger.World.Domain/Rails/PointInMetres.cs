namespace SatisfactoryLedger.World.Domain.Rails;

public sealed record PointInMetres(double X, double Y, double Z)
{
    public PointInMetres Negated() => new(-X, -Y, -Z);

    public double Dot(PointInMetres other) => (X * other.X) + (Y * other.Y) + (Z * other.Z);

    public PointInMetres Normalised()
    {
        double length = Math.Sqrt(Dot(this));
        return length == 0 ? this : new PointInMetres(X / length, Y / length, Z / length);
    }
}
