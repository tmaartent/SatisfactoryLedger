using SatisfactoryLedger.Catalog.Domain.Import;

namespace SatisfactoryLedger.Catalog.Domain.GameObjects;

public class Footprint : ICatalogEntry<Footprint>
{
    private List<ClearanceVolume> _volumes = [];

    private Footprint(FootprintId id, decimal minX, decimal minY, decimal maxX, decimal maxY)
    {
        Id = id;
        MinX = minX;
        MinY = minY;
        MaxX = maxX;
        MaxY = maxY;
    }

    public static Footprint Create(FootprintId id, decimal minX, decimal minY, decimal maxX, decimal maxY)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(maxX, minX);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(maxY, minY);

        return new Footprint(id, minX, minY, maxX, maxY);
    }

    public static Footprint Around(FootprintId id, IReadOnlyCollection<ClearanceBox> boxes)
    {
        ArgumentNullException.ThrowIfNull(boxes);
        if (boxes.Count == 0)
        {
            throw new ArgumentException($"{id.Id} has no clearance boxes to take a footprint from", nameof(boxes));
        }

        List<ClearanceBox> solid = [.. boxes.Where(box => !box.Soft)];
        IReadOnlyCollection<ClearanceBox> covered = solid.Count > 0 ? solid : boxes;
        Footprint footprint = Create(id, covered.Min(box => box.MinX), covered.Min(box => box.MinY), covered.Max(box => box.MaxX), covered.Max(box => box.MaxY));
        footprint._volumes = [.. covered.Select(box => box.Volume).OfType<ClearanceVolume>()];
        return footprint;
    }

    public FootprintId Id { get; }

    public IReadOnlyList<ClearanceVolume> Volumes => _volumes;

    public decimal MinX { get; private set; }

    public decimal MinY { get; private set; }

    public decimal MaxX { get; private set; }

    public decimal MaxY { get; private set; }

    public decimal Width => MaxX - MinX;

    public decimal Length => MaxY - MinY;

    public bool IsInGame { get; private set; } = true;

    public void UpdateFromGame(Footprint fromGame)
    {
        if (!Equals(fromGame))
        {
            throw new ArgumentException($"{fromGame} is the footprint of a different building than {this}", nameof(fromGame));
        }

        (MinX, MinY, MaxX, MaxY) = (fromGame.MinX, fromGame.MinY, fromGame.MaxX, fromGame.MaxY);
        _volumes = [.. fromGame._volumes];
        IsInGame = true;
    }

    public void MarkNoLongerInGame()
    {
        IsInGame = false;
    }

    public override bool Equals(object? obj) => obj is Footprint other && Id.Equals(other.Id);

    public override int GetHashCode() => Id.GetHashCode();

    public override string ToString() => Id.Id;
}