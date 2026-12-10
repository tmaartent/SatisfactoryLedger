namespace SatisfactoryLedger.World.Domain.Rails;

public sealed record TrainRiskKindRow(string Title, string Summary, string Source, TrainRiskOrder Order, Uri SourceUrl);
