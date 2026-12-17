namespace SatisfactoryLedger.World.Contracts.Rails;

public sealed record PlatformDocument(string Id, PlatformKind Kind, string Track, PositionDocument Facing, string? ClassName = null);
