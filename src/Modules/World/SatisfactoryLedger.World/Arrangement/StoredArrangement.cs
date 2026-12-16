namespace SatisfactoryLedger.World.Arrangement;

internal sealed class StoredArrangement
{
    public const string InterruptedTwice = "Interrupted twice: the run was computed twice and ended neither time.";

    public required Guid Id { get; init; }

    public required string World { get; init; }

    public required Guid SnapshotId { get; init; }

    public double? AreaX0 { get; init; }

    public double? AreaY0 { get; init; }

    public double? AreaX1 { get; init; }

    public double? AreaY1 { get; init; }

    public required double PlotWidthMetres { get; init; }

    public required double PlotDepthMetres { get; init; }

    public required double RoadXMetres { get; init; }

    public required double RoadYMetres { get; init; }

    public required int Together { get; init; }

    public required double SpotWeight { get; init; }

    public required double CeilingMetres { get; init; }

    public bool SupplyLines { get; init; }

    public bool Footprints { get; init; }

    public List<WorldRectangle> Exclusions { get; init; } = [];

    public required int Seconds { get; init; }

    public ArrangementRunStatus Status { get; set; }

    public required DateTimeOffset RequestedAt { get; init; }

    public DateTimeOffset? ComputedAt { get; set; }

    public TimeSpan? Duration { get; set; }

    public string? Error { get; set; }

    public int Computes { get; set; }

    public double? GridOriginX { get; set; }

    public double? GridOriginY { get; set; }

    public string? Problem { get; set; }

    public string? Proposal { get; set; }

    public WorldRectangle? Area => AreaX0 is { } x0 && AreaY0 is { } y0 && AreaX1 is { } x1 && AreaY1 is { } y1 ? new WorldRectangle(x0, y0, x1, y1) : null;

    public ArrangementSettings Settings => new(Area, PlotWidthMetres, PlotDepthMetres, RoadXMetres, RoadYMetres, Together, SpotWeight, CeilingMetres, Exclusions, SupplyLines, Footprints);

    public ArrangementGrid? Grid => GridOriginX is { } x && GridOriginY is { } y ? ArrangementGrid.Of(x, y, Settings) : null;

    public bool ComputedTwice => Computes >= 2;

    public void FailAsInterruptedTwice(DateTimeOffset now)
    {
        Status = ArrangementRunStatus.Failed;
        Error = InterruptedTwice;
        ComputedAt = now;
    }
}
