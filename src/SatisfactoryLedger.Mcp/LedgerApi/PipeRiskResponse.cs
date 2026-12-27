namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed record PipeRiskResponse(
    string Kind,
    string PieceClassName,
    DesignRiskPosition Position,
    IReadOnlyList<PipeRiskMachine> Machines,
    bool Unused,
    IReadOnlyList<DesignRiskNumber> Numbers);
