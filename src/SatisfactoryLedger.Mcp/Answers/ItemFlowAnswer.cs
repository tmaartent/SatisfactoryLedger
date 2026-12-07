namespace SatisfactoryLedger.Mcp.Answers;

internal sealed record ItemFlowAnswer(string Item, double NowPerMinute, double AtFullSpeedPerMinute, double ShortPerMinute);
