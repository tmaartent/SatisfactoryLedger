namespace SatisfactoryLedger.World.Domain.Flow.Objects;

public sealed record MachineState(
    BuildableId Machine,
    double Utilisation,
    MachineLimit Limit,
    ItemId? LimitingItem,
    IReadOnlyDictionary<ItemId, double>? StarvedOf = null,
    IReadOnlyDictionary<ItemId, double>? BlockedOn = null);