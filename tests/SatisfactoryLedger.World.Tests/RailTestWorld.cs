using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.Rails;
using SatisfactoryLedger.World.Results;
using SatisfactoryLedger.World.SaveFile;
using SatisfactoryLedger.World.Snapshots;

using Wire = SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.Tests;

internal static class RailTestWorld
{
    private const double SignReach = 40;

    private const double CentimetresPerMetre = 100;

    private static readonly Lazy<SavedWorld> LazySaved = new(() =>
    {
        using FileStream file = File.OpenRead("Fixtures/RailTestWorld.sav");
        return SaveFileReader.Read(file);
    });

    private static readonly Lazy<SnapshotDocument> LazyDocument =
        new(() => SnapshotDocument.FromJson(SnapshotDocument.Create(LazySaved.Value, TestWorldSnapshot.Catalog).ToJson()));

    private static readonly ThreadLocal<RailLayout> LayoutOfThisThread = new(() => DocumentToLayout.LayoutOf(Wire.RailsDocument.From(Document).Layout!));

    public static SavedWorld Saved => LazySaved.Value;

    public static SnapshotDocument Document => LazyDocument.Value;

    public static RailLayout Layout => LayoutOfThisThread.Value!;

    public static RailNetwork Network(string sign)
    {
        PointInMetres at = SignAt(sign);
        return Layout.Networks
            .Select(network => (Network: network, Metres: network.Tracks.Min(track => Distance(track, at))))
            .Where(network => network.Metres <= SignReach)
            .OrderBy(network => network.Metres)
            .Select(network => network.Network)
            .First();
    }

    public static bool IsWithinReachOf(string sign, double x, double y)
    {
        PointInMetres at = SignAt(sign);
        return Math.Sqrt(Math.Pow(x - at.X, 2) + Math.Pow(y - at.Y, 2)) <= SignReach;
    }

    public static PointInMetres SignAt(string sign)
    {
        SavedSign named = Assert.Single(Saved.Signs, saved => string.Equals(saved.Text, sign, StringComparison.OrdinalIgnoreCase));
        return new(named.Position.X / CentimetresPerMetre, named.Position.Y / CentimetresPerMetre, named.Position.Z / CentimetresPerMetre);
    }

    private static double Distance(Track track, PointInMetres at) =>
        track.Curve.Count == 1
            ? track.Curve[0].Location.DistanceTo(at)
            : track.Curve.Zip(track.Curve.Skip(1), (from, to) => Distance(from.Location, to.Location, at)).Min();

    private static double Distance(PointInMetres from, PointInMetres to, PointInMetres at)
    {
        double dx = to.X - from.X, dy = to.Y - from.Y, dz = to.Z - from.Z;
        double lengthSquared = (dx * dx) + (dy * dy) + (dz * dz);
        double t = lengthSquared == 0 ? 0 : Math.Clamp((((at.X - from.X) * dx) + ((at.Y - from.Y) * dy) + ((at.Z - from.Z) * dz)) / lengthSquared, 0, 1);
        return new PointInMetres(from.X + (t * dx), from.Y + (t * dy), from.Z + (t * dz)).DistanceTo(at);
    }
}
