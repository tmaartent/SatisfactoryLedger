namespace SatisfactoryLedger.World.Domain.Rails;

public sealed record RailDesignRiskKindRow(string Title, string Summary, string Source, RailDesignRiskOrder Order, Uri SourceUrl);
