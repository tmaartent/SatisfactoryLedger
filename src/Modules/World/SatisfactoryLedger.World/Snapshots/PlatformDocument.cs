using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.Snapshots;

internal sealed record PlatformDocument(string Id, PlatformKind Kind, string Track, PositionDocument Facing);
