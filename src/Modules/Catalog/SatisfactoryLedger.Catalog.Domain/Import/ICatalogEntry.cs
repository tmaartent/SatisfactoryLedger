namespace SatisfactoryLedger.Catalog.Domain.Import;

public interface ICatalogEntry<in TEntry>
{
    bool IsInGame { get; }

    void UpdateFromGame(TEntry fromGame);

    void MarkNoLongerInGame();
}