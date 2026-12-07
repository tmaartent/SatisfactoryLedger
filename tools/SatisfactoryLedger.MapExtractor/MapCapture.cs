namespace SatisfactoryLedger.MapExtractor;

internal sealed record MapCapture(double CentreX, double CentreY, double Width, IReadOnlyList<MapImage> Images);
