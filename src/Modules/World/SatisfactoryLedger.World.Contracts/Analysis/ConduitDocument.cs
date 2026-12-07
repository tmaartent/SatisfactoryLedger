namespace SatisfactoryLedger.World.Contracts.Analysis;

public sealed record ConduitDocument(string Id, double? Capacity, Carries Carries) : FlowNodeDocument(Id);