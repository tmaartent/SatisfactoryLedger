namespace SatisfactoryLedger.World.Domain.Rails;

public sealed record PointInMetres(double X, double Y, double Z)
{
    public const double CentimetresPerMetre = 100;

    public static PointInMetres OfCentimetres(double x, double y, double z) =>
        new(x / CentimetresPerMetre, y / CentimetresPerMetre, z / CentimetresPerMetre);

    public PointInMetres Negated() => new(-X, -Y, -Z);

    public double Dot(PointInMetres other) => (X * other.X) + (Y * other.Y) + (Z * other.Z);

    public PointInMetres Normalised()
    {
        double length = Math.Sqrt(Dot(this));
        return length == 0 ? this : new PointInMetres(X / length, Y / length, Z / length);
    }

    public double DistanceTo(PointInMetres other)
    {
        PointInMetres between = new(other.X - X, other.Y - Y, other.Z - Z);
        return Math.Sqrt(between.Dot(between));
    }

    public double DistanceToSegment(PointInMetres from, PointInMetres to)
    {
        PointInMetres along = new(to.X - from.X, to.Y - from.Y, to.Z - from.Z);
        PointInMetres towardsThis = new(X - from.X, Y - from.Y, Z - from.Z);
        double squared = along.Dot(along);
        double share = squared == 0 ? 0 : Math.Clamp(towardsThis.Dot(along) / squared, 0, 1);
        return DistanceTo(new PointInMetres(from.X + (share * along.X), from.Y + (share * along.Y), from.Z + (share * along.Z)));
    }

    public double DistanceOnTheMapTo(PointInMetres other) => (this with { Z = 0 }).DistanceTo(other with { Z = 0 });

    public PointInMetres MidwayTo(PointInMetres other) => new((X + other.X) / 2, (Y + other.Y) / 2, (Z + other.Z) / 2);
}
