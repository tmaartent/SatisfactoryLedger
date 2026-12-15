namespace SatisfactoryLedger.World.Contracts.Rails;

public sealed record RailsDocument(int Version, RailLayoutDocument? Layout)
{
    public const int CurrentVersion = 1;
}
