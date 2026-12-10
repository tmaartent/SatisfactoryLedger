using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.Snapshots;

internal sealed record VehicleDocument(string Id, VehicleKind Kind, bool FacesBackwards);
