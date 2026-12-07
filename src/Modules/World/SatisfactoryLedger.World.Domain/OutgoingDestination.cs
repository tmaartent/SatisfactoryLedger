namespace SatisfactoryLedger.World.Domain;

public sealed record OutgoingDestination(OutputDestinationKind Kind, Guid? Owner, string? Building, double PerMinute);
