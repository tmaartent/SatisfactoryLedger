namespace SatisfactoryLedger.World.Contracts.Arrangement;

public sealed record ArrangementLinkDocument(
    string From, string To, int Belts, int WeightPercent = 100, int Pipes = 0, IReadOnlyList<BeltLoadDocument>? Loads = null);
