namespace SatisfactoryLedger.World.Domain.Rails;

public sealed record RailRiskKindRow<TOrder>(string Title, string Summary, string Source, TOrder Order, Uri SourceUrl)
    where TOrder : struct, Enum;
