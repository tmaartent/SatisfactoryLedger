using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.Rails;

internal sealed record VehicleResponse(string Id, VehicleKind Kind, bool FacesBackwards);
