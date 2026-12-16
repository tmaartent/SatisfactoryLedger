using System.Globalization;

namespace SatisfactoryLedger.SaveTrains;

internal sealed record Place(double X, double Y, double Z)
{
    private const double CentimetresPerMetre = 100;

    public static Place OfActorAt(float x, float y, float z) =>
        new(x / CentimetresPerMetre, y / CentimetresPerMetre, z / CentimetresPerMetre);

    public double MetresTo(Place other) =>
        Math.Sqrt(Math.Pow(X - other.X, 2) + Math.Pow(Y - other.Y, 2) + Math.Pow(Z - other.Z, 2));

    public override string ToString() =>
        string.Create(CultureInfo.InvariantCulture, $"{X:N0}, {Y:N0}");
}
