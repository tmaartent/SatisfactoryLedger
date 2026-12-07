using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Pipes;
using SatisfactoryLedger.World.SaveFile;
using SatisfactoryLedger.World.Snapshots;

// The domain's class has the name of this namespace.
using PipeDesignRisks = SatisfactoryLedger.World.Domain.Pipes.DesignRisks;

namespace SatisfactoryLedger.World.DesignRisks;

/// <summary>The design risks of a snapshot (#133), from its pipe networks as stored.</summary>
internal static class SnapshotDesignRisks
{
    private const double CentimetresPerMetre = 100;

    /// <summary>The snapshot version that first says which way a pump pushes.</summary>
    private const int FirstWithPumpDirection = 15;

    /// <summary>The snapshot version that first says whether a pump has a power line, and which way a valve points.</summary>
    private const int FirstWithPumpPowerAndValves = 16;

    public static DesignRisksResponse For(SnapshotDocument snapshot)
    {
        Dictionary<string, BuildableDocument> byId = snapshot.Buildables.ToDictionary(buildable => buildable.Id, StringComparer.Ordinal);
        DesignRiskReport report = PipeDesignRisks.Find(LayoutOf(snapshot, byId));
        return new DesignRisksResponse(
            [
                .. report.Risks.Select(risk => new DesignRiskResponse(
                    risk.Kind,
                    risk.Piece.Id,
                    PositionOf(byId[risk.Piece.Id]),
                    [.. risk.Machines.Select(machine => byId[machine.Id]).Select(machine => new DesignRiskMachine(machine.Id, machine.ClassName, machine.Recipe))],
                    risk.Unconnected,
                    [])),
            ],
            [
                .. Enum.GetValues<DesignRiskKind>().Select(kind =>
                {
                    (string title, string summary, string pages) = DesignRiskTexts.Of(kind);
                    return new DesignRiskKindResponse(kind, title, summary, pages, report.Risks.Count(risk => risk.Kind == kind), !report.Unchecked.Contains(kind));
                }),
            ]);
    }

    private static PipeLayout LayoutOf(SnapshotDocument snapshot, Dictionary<string, BuildableDocument> byId)
    {
        // A connection between a pipe piece and a building that isn't one: the building at that pipe's end.
        List<PipeEnd> ends =
        [
            .. snapshot.Connections
                .SelectMany(connection => new[]
                {
                    (Pipe: connection.From, Building: connection.To, PutsIn: false),
                    (Pipe: connection.To, Building: connection.From, PutsIn: true),
                })
                .Where(end => byId.TryGetValue(end.Pipe, out BuildableDocument? pipe) && pipe.IsPipePiece
                    && byId.TryGetValue(end.Building, out BuildableDocument? building) && !building.IsPipePiece
                    // Each network's hub (ADR-0023) is the model's, not a building.
                    && building.Kind != LogisticsKind.PipeNetwork)
                .Distinct()
                .Select(end => new PipeEnd(BuildableId.Of(end.Building), BuildableId.Of(end.Pipe), byId[end.Building].BuildableKind == BuildableKind.Station, end.PutsIn)),
        ];
        return new PipeLayout(
            [.. snapshot.Buildables.Where(buildable => buildable.IsPipePiece).Select(PartOf)],
            [.. (snapshot.PipeLinks ?? []).Select(link => (BuildableId.Of(link.A), BuildableId.Of(link.B)))],
            [.. snapshot.PipeNetworks().Select(network => (IReadOnlySet<BuildableId>)network.Select(BuildableId.Of).ToHashSet())],
            ends,
            (snapshot.Version >= FirstWithPumpDirection ? KnownPipeFacts.PumpDirection : KnownPipeFacts.None)
                | (snapshot.Version >= FirstWithPumpPowerAndValves ? KnownPipeFacts.PumpPowerAndValveDirection : KnownPipeFacts.None));
    }

    private static DesignRiskPosition? PositionOf(BuildableDocument piece) =>
        (piece.Curve is { Count: > 0 } curve ? curve[curve.Count / 2].Location : piece.Position) is { } at
            ? new DesignRiskPosition(at.X / CentimetresPerMetre, at.Y / CentimetresPerMetre, at.Z / CentimetresPerMetre)
            : null;

    private static PipePart PartOf(BuildableDocument piece) => new(
        BuildableId.Of(piece.Id),
        piece.Kind switch
        {
            LogisticsKind.PipeJunction => PipePartKind.Junction,
            LogisticsKind.FluidBuffer => PipePartKind.Buffer,
            _ when GameClasses.IsPump(piece.ClassName) => PipePartKind.Pump,
            _ when GameClasses.IsValve(piece.ClassName) => PipePartKind.Valve,
            _ => PipePartKind.Pipe,
        },
        piece.HasPowerConnection,
        piece.PumpsInto is { } outlet ? BuildableId.Of(outlet) : null);
}
