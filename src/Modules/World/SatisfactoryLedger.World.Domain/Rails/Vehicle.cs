namespace SatisfactoryLedger.World.Domain.Rails;

public sealed record Vehicle(BuildableId Id, VehicleKind Kind, bool FacesBackwards);
