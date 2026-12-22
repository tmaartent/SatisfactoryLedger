namespace SatisfactoryLedger.World.Domain.Rails;

public sealed record Car(BuildableId Id, CarKind Kind, bool FacesBackwards);
