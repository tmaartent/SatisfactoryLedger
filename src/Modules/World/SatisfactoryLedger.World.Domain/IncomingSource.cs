namespace SatisfactoryLedger.World.Domain;

public sealed record IncomingSource(
    InputSourceKind Kind,
    Guid? Owner,
    string? Building,
    BuildableId? Id,
    double PerMinute,
    IReadOnlyList<BuildableId> Machines);
