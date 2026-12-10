namespace SatisfactoryLedger.World.Domain.Rails;

public sealed record RailDesignRiskReport(
    IReadOnlyList<RailDesignRisk> Risks,
    IReadOnlyDictionary<RailDesignRiskKind, string> NotChecked)
{
    public static RailDesignRiskReport WithoutRails { get; } = new(
        [],
        Enum.GetValues<RailDesignRiskKind>().ToDictionary(kind => kind, _ => RailDesignRiskKinds.NotCheckedWithoutRails));
}
