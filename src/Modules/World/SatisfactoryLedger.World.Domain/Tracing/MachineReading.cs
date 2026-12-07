using SatisfactoryLedger.World.Domain.Flow.Objects;

namespace SatisfactoryLedger.World.Domain.Tracing;

public sealed record MachineReading(
    MachineLimit Limit,
    double Utilisation,
    IReadOnlyDictionary<ItemId, double> StarvedOf,
    IReadOnlyDictionary<ItemId, double> BlockedOn);
