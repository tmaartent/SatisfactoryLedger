namespace SatisfactoryLedger.World.Arrangement;

internal sealed record ExistingWay(WorldPoint Entry, IReadOnlyList<WorldPoint> Outside);
