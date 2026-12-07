using SatisfactoryLedger.Mcp.LedgerApi;

namespace SatisfactoryLedger.Mcp.Answers;

internal sealed record FactoryFindings(
    string FactoryId,
    string Name,
    MachineCounts Machines,
    IReadOnlyList<ItemFlowAnswer> Input,
    IReadOnlyList<ItemFlowAnswer> Output,
    FactoryPower? Power,
    IReadOnlyList<MachineGroup> BelowFullSpeed);
