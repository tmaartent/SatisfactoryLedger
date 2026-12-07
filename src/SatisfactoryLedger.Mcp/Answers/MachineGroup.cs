namespace SatisfactoryLedger.Mcp.Answers;

internal sealed record MachineGroup(
    string Building,
    string? Recipe,
    string Status,
    int Machines,
    double AverageUtilisationPercent,
    double MachinesLost,
    IReadOnlyDictionary<string, int>? ShortOf,
    IReadOnlyDictionary<string, int>? BlockedOn);
