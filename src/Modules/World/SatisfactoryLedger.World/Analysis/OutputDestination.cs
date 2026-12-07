using SatisfactoryLedger.World.Domain;

namespace SatisfactoryLedger.World.Analysis;

internal sealed record OutputDestination(OutputDestinationKind Kind, Guid? FactoryId, string? Factory, string? Building, double PerMinute);
