using SatisfactoryLedger.World.Domain;

namespace SatisfactoryLedger.World.SaveFile;

public sealed record SavedLogistics(
    BuildableId Id,
    string ClassName,
    LogisticsKind Kind,
    IReadOnlyList<SortRule>? SortRules = null,
    IReadOnlyList<int>? InputPriorities = null) : SavedBuildable(Id, ClassName)
{
    public IReadOnlyList<SavedCurvePoint>? Curve { get; init; }

    public IReadOnlyDictionary<string, decimal>? Contents { get; init; }

    public int LooseEnds { get; init; }

    public BuildableId? PumpsInto { get; init; }

    public bool? HasPowerConnection { get; init; }

    public decimal? FlowLimit { get; init; }
}