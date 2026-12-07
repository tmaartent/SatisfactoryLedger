namespace SatisfactoryLedger.Mcp.Answers;

internal sealed record MachinesFound(int Total, IReadOnlyList<MachineAnswer> Machines);
