using SatisfactoryLedger.World.Domain;

namespace SatisfactoryLedger.World.Analysis;

internal sealed record InputSource(
    InputSourceKind Kind,
    Guid? FactoryId,
    string? Factory,
    string? Building,
    string? Id,
    double PerMinute);
