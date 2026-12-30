using SatisfactoryLedger.Catalog.Domain.Import;

namespace SatisfactoryLedger.Catalog.Domain.GameObjects;

public class Foundation : ICatalogEntry<Foundation>
{
    private Foundation(FoundationId id, FoundationShape shape, decimal sizeX, decimal sizeY, decimal height)
    {
        Id = id;
        Shape = shape;
        SizeX = sizeX;
        SizeY = sizeY;
        Height = height;
    }

    public static Foundation Create(FoundationId id, FoundationShape shape, decimal sizeX, decimal sizeY, decimal height)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sizeX);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sizeY);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);

        return new Foundation(id, shape, sizeX, sizeY, height);
    }

    public FoundationId Id { get; }

    public FoundationShape Shape { get; private set; }

    public decimal SizeX { get; private set; }

    public decimal SizeY { get; private set; }

    public decimal Height { get; private set; }

    public decimal Rise => Form is (FoundationTop.Flat, FoundationSlope.None) ? 0 : Height;

    public FoundationTop Top => Form.Top;

    public FoundationSlope Slope => Form.Slope;

    private (FoundationTop Top, FoundationSlope Slope) Form => Shape switch
    {
        FoundationShape.Flat or FoundationShape.InnerCornerExtension or FoundationShape.OuterCornerExtension => (FoundationTop.Flat, FoundationSlope.None),
        FoundationShape.Ramp or FoundationShape.DoubleRamp or FoundationShape.Stairs => (FoundationTop.Sloped, FoundationSlope.DownTowardsX),
        FoundationShape.UpCornerRamp => (FoundationTop.Sloped, FoundationSlope.DownToTwoSides),
        FoundationShape.DownCornerRamp => (FoundationTop.Sloped, FoundationSlope.DownToOneCorner),
        FoundationShape.InvertedRamp => (FoundationTop.Flat, FoundationSlope.DownTowardsX),
        FoundationShape.InvertedDownCornerRamp => (FoundationTop.Flat, FoundationSlope.DownToTwoSides),
        FoundationShape.InvertedUpCornerRamp => (FoundationTop.Flat, FoundationSlope.DownToOneCorner),
        _ => (FoundationTop.Neither, FoundationSlope.None),
    };

    public bool IsInGame { get; private set; } = true;

    public void UpdateFromGame(Foundation fromGame)
    {
        if (!Equals(fromGame))
        {
            throw new ArgumentException($"{fromGame} is a different foundation than {this}", nameof(fromGame));
        }

        (Shape, SizeX, SizeY, Height) = (fromGame.Shape, fromGame.SizeX, fromGame.SizeY, fromGame.Height);
        IsInGame = true;
    }

    public void MarkNoLongerInGame() => IsInGame = false;

    public override bool Equals(object? obj) => obj is Foundation other && other.Id == Id;

    public override int GetHashCode() => Id.GetHashCode();

    public override string ToString() => Id.Id;
}
