namespace SatisfactoryLedger.World.Domain.Arrangement;

public sealed record ArrangementLink(string From, string To, int Belts, int WeightPercent = 100, int Pipes = 0)
{
    public int BeltsAndPipes => Belts + Pipes;
}
