using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.Rails;

internal sealed record CarResponse(string Id, CarKind Kind, bool FacesBackwards);
