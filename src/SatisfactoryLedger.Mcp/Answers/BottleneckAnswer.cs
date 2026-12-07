namespace SatisfactoryLedger.Mcp.Answers;

internal sealed record BottleneckAnswer(
    string Id, string Building, double CarriesPerMinute, double CapacityPerMinute, double OfferedMorePerMinute, Metres? PositionMetres);
