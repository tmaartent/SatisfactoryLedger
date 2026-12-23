namespace SatisfactoryLedger.World.Domain.Risks;

public sealed record RiskKindRow<TOrder>(string Title, string Summary, string Source, TOrder Order, Uri SourceUrl)
    where TOrder : struct, Enum;
