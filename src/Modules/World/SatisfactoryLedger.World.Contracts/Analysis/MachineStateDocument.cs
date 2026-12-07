namespace SatisfactoryLedger.World.Contracts.Analysis;

public sealed record MachineStateDocument(
    string Id,
    double Utilisation,
    MachineLimit Limit,
    string? LimitingItem = null,
    IReadOnlyDictionary<string, double>? StarvedOf = null,
    IReadOnlyDictionary<string, double>? BlockedOn = null);