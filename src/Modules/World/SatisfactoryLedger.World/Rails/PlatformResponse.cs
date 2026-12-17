using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.Rails;

internal sealed record PlatformResponse(string Id, PlatformKind Kind, TrackPosition From, TrackPosition To, bool TurnedRound, RailBuildingResponse? Building);
