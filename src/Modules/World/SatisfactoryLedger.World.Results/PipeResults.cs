using SatisfactoryLedger.SharedKernel;
using SatisfactoryLedger.World.Contracts.Pipes;
using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Pipes;
using SatisfactoryLedger.World.Domain.Risks;

using Wire = SatisfactoryLedger.World.Contracts.Pipes;

namespace SatisfactoryLedger.World.Results;

public static class PipeResults
{
    private const int MetreDecimals = 1;
    private const int PercentDecimals = 1;

    extension(PipeResult)
    {
        public static PipeResult Compute(PipeLayoutDocument layout)
        {
            ArgumentNullException.ThrowIfNull(layout);
            PipeLayout pipes = LayoutOf(layout);
            RiskReport<Domain.Pipes.DesignRiskKind, DesignRisk> report = DesignRisks.Find(pipes);
            Dictionary<string, PipePartDocument> parts = layout.Parts.ToDictionary(part => part.Id, StringComparer.Ordinal);
            Dictionary<string, PipeBuildingDocument> buildings = layout.Buildings.ToDictionary(building => building.Id, StringComparer.Ordinal);
            return new PipeResult(
                PipeResult.CurrentVersion,
                [
                    .. report.Risks.Select(risk => new PipeDesignRiskDocument(
                        risk.Kind.As<Wire.DesignRiskKind>(),
                        risk.Piece.Id,
                        parts[risk.Piece.Id].Position ?? throw new InvalidOperationException($"The pipe piece {risk.Piece.Id} has no place in the world."),
                        [.. risk.Machines.Select(machine => buildings[machine.Id]).Select(machine => new DesignRiskMachineDocument(machine.Id, machine.ClassName, machine.Recipe))],
                        risk.Unconnected,
                        [.. risk.Numbers.Select(NumberOf)],
                        risk.Placement is { } placement ? placement.As<Wire.SecondaryOutputPlacement>() : null)),
                ],
                [.. report.Kinds.Select(KindOf)],
                HeadLiftsOf(layout, pipes));
        }
    }

    internal static DesignRiskNumberDocument NumberOf(Domain.Pipes.DesignRiskNumber number)
    {
        ArgumentNullException.ThrowIfNull(number);
        return number switch
        {
            { PerMinute: { } rate } => new DesignRiskNumberDocument(number.Name, rate.ToDouble(), "m³/min"),
            { Count: { } count } => new DesignRiskNumberDocument(number.Name, count, null),
            { Metres: { } metres } => new DesignRiskNumberDocument(number.Name, Math.Round(metres, MetreDecimals), "m"),
            { Percent: { } percent } => new DesignRiskNumberDocument(number.Name, Math.Round(percent, PercentDecimals), "%"),
            _ => throw new ArgumentOutOfRangeException(nameof(number), number, "A number without a value."),
        };
    }

    private static DesignRiskKindDocument KindOf(RiskKindCount<Domain.Pipes.DesignRiskKind> kind)
    {
        DesignRiskKindRow row = DesignRiskKinds.Of(kind.Kind);
        return new DesignRiskKindDocument(
            kind.Kind.As<Wire.DesignRiskKind>(),
            row.Title,
            row.Summary,
            row.Pages,
            kind.Count,
            kind.NotCheckedBecause is null,
            kind.NotCheckedBecause);
    }

    private static List<PipeHeadLiftDocument> HeadLiftsOf(PipeLayoutDocument layout, PipeLayout pipes)
    {
        if (!layout.Known.HasFlag(Wire.KnownPipeFacts.PumpDirection | Wire.KnownPipeFacts.Gases))
        {
            return [];
        }

        HashSet<string> segments = [.. layout.Parts.Where(part => part.IsSegment).Select(part => part.Id)];
        return
        [
            .. HeadLift.Statuses(pipes.Heights, pipes.Links, pipes.Outputs)
                .Where(status => segments.Contains(status.Key.Id))
                .Select(status => new PipeHeadLiftDocument(
                    status.Key.Id, status.Value.Status.As<Wire.HeadLiftStatus>(), Math.Round(status.Value.Metres, MetreDecimals))),
        ];
    }

    private static PipeLayout LayoutOf(PipeLayoutDocument layout)
    {
        Dictionary<(BuildableId Pipe, BuildableId Next), double> endHeights = [];
        foreach (PipeEndHeightDocument end in layout.EndHeights)
        {
            endHeights[(BuildableId.Of(end.Pipe), BuildableId.Of(end.Next))] = end.Metres;
        }

        return new PipeLayout(
            [.. layout.Parts.Select(PartOf)],
            [.. layout.Links.Select(link => (BuildableId.Of(link.A), BuildableId.Of(link.B)))],
            [.. layout.Networks.Select(network => ((IReadOnlySet<BuildableId>)network.Pieces.Select(BuildableId.Of).ToHashSet(), network.IsGasLine))],
            [.. layout.Ends.Select(EndOf)],
            layout.Known.As<Domain.Pipes.KnownPipeFacts>(),
            [.. layout.Heights.Select(PieceOf)],
            [.. layout.Outputs.Select(output => new FluidOutput(BuildableId.Of(output.Pipe), output.PipeEndHeightMetres))],
            endHeights);
    }

    private static PipePart PartOf(PipePartDocument part) => new(
        BuildableId.Of(part.Id),
        part.Kind.As<Domain.Pipes.PipePartKind>(),
        part.HasPower,
        part.Outlet is { } outlet ? BuildableId.Of(outlet) : null,
        part.FlowLimit is { } limit ? Rate.FromExactString(limit) : null,
        part.IsSegment,
        part.BufferTopMetres,
        part.IsMk2,
        part.BottomMetres,
        part.TopMetres);

    private static PipeEnd EndOf(PipeEndDocument end) => new(
        BuildableId.Of(end.Building),
        BuildableId.Of(end.Pipe),
        end.IsStation,
        end.PutsIn,
        end.Rate is { } rate ? Rate.FromExactString(rate) : null,
        end.EndMetres,
        end.Fluid is { } fluid ? ItemId.Of(fluid) : null,
        end.IsSecondaryOutput);

    private static PipePiece PieceOf(PipePieceDocument piece) => new(
        BuildableId.Of(piece.Id),
        piece.TopMetres,
        piece.Lift is { } lift ? new PumpLift(lift.HeadLiftMetres, BuildableId.Of(lift.Outlet)) : null,
        piece.CarriesGas);
}
