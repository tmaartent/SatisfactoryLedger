using SatisfactoryLedger.Mcp.Answers;
using SatisfactoryLedger.Mcp.Catalog;
using SatisfactoryLedger.Mcp.LedgerApi;

namespace SatisfactoryLedger.Mcp.DesignRisks;

internal sealed class PipeRisks(LedgerClient ledger, GameDataSource gameData) : IDesignRiskFamily
{
    public string Name => "pipe";

    public async Task<WorkedOut<FamilyRisks>> ReadAsync(string snapshotId, CancellationToken cancellationToken)
    {
        GameData game = await gameData.GetAsync(cancellationToken);
        return (await ledger.GetPipeRisksAsync(snapshotId, cancellationToken)).Map(pipes => Of(pipes, game));
    }

    private FamilyRisks Of(PipeRisksResponse pipes, GameData game) =>
        FamilyRisks.Of(pipes.Kinds, notCheckedBecause: null, pipes.Risks, risk => risk.Kind, (risk, kind) => AnswerOf(risk, kind, game));

    private DesignRiskAnswer AnswerOf(PipeRiskResponse risk, RiskKindResponse kind, GameData game)
    {
        string piece = game.Building(risk.PieceClassName);
        string[] machines = [.. risk.Machines.Select(machine => game.Building(machine.ClassName))];
        string network = machines.Length == 0
            ? "an unconnected pipe network with no machines"
            : $"the {(risk.Unused ? "unconnected " : "")}pipe network of {Wording.Counted(machines)}";
        return DesignRiskAnswer.Of(Name, kind, $"{piece}, on {network}", [piece, .. machines], risk.Position, risk.Numbers, risk.Unused);
    }
}
