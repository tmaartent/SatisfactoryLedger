namespace SatisfactoryLedger.World.Contracts.Analysis;

public sealed record MachineDocument(
    string Id,
    IReadOnlyDictionary<string, double> Demand,
    IReadOnlyDictionary<string, double> Production,
    IReadOnlyList<string>? Stocked = null,
    IReadOnlyList<string>? Leaving = null) : FlowNodeDocument(Id);