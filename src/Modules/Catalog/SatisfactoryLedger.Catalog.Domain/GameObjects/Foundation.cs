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

    public decimal Rise => Shape is FoundationShape.Flat or FoundationShape.InnerCornerExtension or FoundationShape.OuterCornerExtension ? 0 : Height;

    public FoundationTop Top => Shape switch
    {
        FoundationShape.Flat or FoundationShape.InnerCornerExtension or FoundationShape.OuterCornerExtension
            or FoundationShape.InvertedRamp or FoundationShape.InvertedUpCornerRamp or FoundationShape.InvertedDownCornerRamp => FoundationTop.Flat,
        FoundationShape.Ramp or FoundationShape.DoubleRamp or FoundationShape.UpCornerRamp or FoundationShape.DownCornerRamp
            or FoundationShape.Stairs => FoundationTop.Sloped,
        _ => FoundationTop.Neither,
    };

    public FoundationSlope Slope => Shape switch
    {
        FoundationShape.Ramp or FoundationShape.DoubleRamp or FoundationShape.Stairs or FoundationShape.InvertedRamp => FoundationSlope.DownTowardsX,
        FoundationShape.UpCornerRamp or FoundationShape.InvertedDownCornerRamp => FoundationSlope.DownToTwoSides,
        FoundationShape.DownCornerRamp or FoundationShape.InvertedUpCornerRamp => FoundationSlope.DownToOneCorner,
        _ => FoundationSlope.None,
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
