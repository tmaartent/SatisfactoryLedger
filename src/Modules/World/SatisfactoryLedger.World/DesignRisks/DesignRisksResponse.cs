using SatisfactoryLedger.World.Contracts.Pipes;

namespace SatisfactoryLedger.World.DesignRisks;

internal sealed record DesignRisksResponse(IReadOnlyList<DesignRiskResponse> Risks, IReadOnlyList<DesignRiskKindResponse> Kinds)
{
    public static DesignRisksResponse From(PipeResult result) => new(
        [
            .. result.Risks.Select(risk => new DesignRiskResponse(
                risk.Kind,
                risk.Piece,
                risk.PieceClassName,
                new DesignRiskPosition(risk.Position.X, risk.Position.Y, risk.Position.Z),
                [.. risk.Machines.Select(machine => new DesignRiskMachine(machine.Id, machine.ClassName, machine.Recipe))],
                risk.Unconnected,
                [.. risk.Numbers.Select(DesignRiskNumber.From)],
                risk.Placement)),
        ],
        [.. result.Kinds.Select(kind => new DesignRiskKindResponse(kind.Kind, kind.Title, kind.Summary, kind.Pages, kind.Count, kind.Checked, kind.NotCheckedBecause))]);
}
