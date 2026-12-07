namespace SatisfactoryLedger.Mcp.Answers;

internal sealed record UnusedSupplyAnswer(
    string Id, string Building, string Item, double OfferedPerMinute, double DeliveredPerMinute, double UnusedPerMinute, Metres? PositionMetres);
