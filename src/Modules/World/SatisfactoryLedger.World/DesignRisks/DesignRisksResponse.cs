using SatisfactoryLedger.World.Contracts.Pipes;

namespace SatisfactoryLedger.World.DesignRisks;

internal sealed record DesignRisksResponse(IReadOnlyList<DesignRiskResponse> Risks, IReadOnlyList<RiskKindResponse<DesignRiskKind, DesignRiskOrder>> Kinds)
{
    public static DesignRisksResponse From(PipeResult result) => new(
        [
            .. result.DesignRisks.Risks.Select(risk => new DesignRiskResponse(
                risk.Kind,
                risk.Piece,
                risk.PieceClassName,
                new DesignRiskPosition(risk.Position.X, risk.Position.Y, risk.Position.Z),
                [.. risk.Machines.Select(machine => new DesignRiskMachine(machine.Id, machine.ClassName, machine.Recipe))],
                risk.Unused,
                [.. risk.Numbers.Select(DesignRiskNumber.From)],
                risk.Placement)),
        ],
        [.. result.DesignRisks.Kinds.Select(kind => kind.ToResponse())]);
}
