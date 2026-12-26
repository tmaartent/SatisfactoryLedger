using System.Text.RegularExpressions;

using SatisfactoryLedger.Mcp.Answers;
using SatisfactoryLedger.Mcp.Catalog;
using SatisfactoryLedger.Mcp.LedgerApi;

namespace SatisfactoryLedger.Mcp.DesignRisks;

internal sealed partial class PipeRisks(LedgerClient ledger, GameDataSource gameData) : IDesignRiskFamily
{
    public string Name => "pipe";

    public async Task<WorkedOut<FamilyRisks>> ReadAsync(string snapshotId, CancellationToken cancellationToken)
    {
        GameData game = await gameData.GetAsync(cancellationToken);
        return (await ledger.GetPipeRisksAsync(snapshotId, cancellationToken)).Map(pipes => Of(pipes, game));
    }

    private FamilyRisks Of(PipeRisksResponse pipes, GameData game)
    {
        Dictionary<string, RiskKindResponse> kindOf = pipes.Kinds.ToDictionary(kind => kind.Kind);
        return new FamilyRisks(pipes.Kinds, NotCheckedBecause: null, [.. pipes.Risks.Select(risk => AnswerOf(risk, kindOf[risk.Kind], game))]);
    }

    private DesignRiskAnswer AnswerOf(PipeRiskResponse risk, RiskKindResponse kind, GameData game)
    {
        string piece = ClassInAnId().Match(risk.Piece) is { Success: true } match ? game.Building(match.Groups["class"].Value) : "Pipe piece";
        List<KeyValuePair<string, int>> machines = [.. risk.Machines.CountBy(machine => game.Building(machine.ClassName)).OrderByDescending(building => building.Value)];
        string network = machines.Count == 0
            ? "a pipe network with no machines"
            : $"the pipe network of {Wording.List([.. machines.Select(building => building.Value == 1 ? building.Key : $"{building.Key} ×{building.Value}")])}";
        return DesignRiskAnswer.Of(
            Name, kind, $"{piece}, on {network}", [piece, .. machines.Select(building => building.Key)], risk.Position, risk.Numbers, risk.Unconnected);
    }

    [GeneratedRegex(@"\.(?<class>Build_\w+_C)_\d+$")]
    private static partial Regex ClassInAnId();
}
