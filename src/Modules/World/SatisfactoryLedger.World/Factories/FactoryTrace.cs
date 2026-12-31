namespace SatisfactoryLedger.World.Factories;

internal sealed record FactoryTrace(
    Guid FactoryId,
    string Name,
    bool Traceable,
    IReadOnlyList<MachineSummary> Machines,
    int Logistics,
    IReadOnlyList<string> OwnLogistics,
    IReadOnlyList<int> Slabs,
    IReadOnlyList<FloorSummary> Floors,
    RoofSummary? Roof,
    IReadOnlyList<ConnectionSummary> Outputs,
    IReadOnlyList<ConnectionSummary> Inputs,
    IReadOnlyList<BuildableReference> Missing);
