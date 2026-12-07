namespace SatisfactoryLedger.Catalog.Domain.Map;

public sealed class MapArt
{
    private MapArt(string gameVersion, double x0, double y0, double width, double height)
    {
        GameVersion = gameVersion;
        X0 = x0;
        Y0 = y0;
        Width = width;
        Height = height;
    }

    public static MapArt Create(string gameVersion, double x0, double y0, double width, double height, IReadOnlyList<MapArtTile> tiles)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(gameVersion);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        ArgumentNullException.ThrowIfNull(tiles);
        if (tiles.Any(tile => tile.Image.Length == 0))
        {
            throw new ArgumentException("Every tile of the map art needs an image.", nameof(tiles));
        }

        int columns = tiles.Count == 0 ? 0 : tiles.Max(tile => tile.Column) + 1;
        int rows = tiles.Count == 0 ? 0 : tiles.Max(tile => tile.Row) + 1;
        bool formsFullGrid = tiles.Count > 0
            && tiles.All(tile => tile.Column >= 0 && tile.Row >= 0)
            && tiles.Select(tile => (tile.Column, tile.Row)).Distinct().Count() == tiles.Count
            && tiles.Count == columns * rows;
        if (!formsFullGrid)
        {
            throw new ArgumentException("The map art's tiles must form a full grid, each tile once.", nameof(tiles));
        }

        return new MapArt(gameVersion.Trim(), x0, y0, width, height) { Tiles = tiles };
    }

    public string GameVersion { get; }

    public double X0 { get; }

    public double Y0 { get; }

    public double Width { get; }

    public double Height { get; }

    public IReadOnlyList<MapArtTile> Tiles { get; private init; } = [];

    public MapArtBounds Bounds => new(X0, Y0, X0 + Width, Y0 + Height);
}
