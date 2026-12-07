namespace SatisfactoryLedger.World.Arrangement;

internal sealed record ExistingWayResponse(string SpotId, IReadOnlyList<WorldPoint> Points);
