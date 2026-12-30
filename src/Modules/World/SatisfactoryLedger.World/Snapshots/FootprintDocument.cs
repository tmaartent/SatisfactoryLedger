namespace SatisfactoryLedger.World.Snapshots;

internal sealed record FootprintDocument(string Id, decimal MinX, decimal MinY, decimal MaxX, decimal MaxY, IReadOnlyList<VolumeDocument>? Volumes = null)
{
    public IReadOnlyList<(double X, double Y)> CornersAt(PositionDocument position, double? yaw)
    {
        (double sin, double cos) = Math.SinCos((yaw ?? 0) * Math.PI / 180);
        (double X, double Y) Corner(decimal x, decimal y) =>
            (position.X + ((double)x * cos) - ((double)y * sin), position.Y + ((double)x * sin) + ((double)y * cos));
        return [Corner(MinX, MinY), Corner(MaxX, MinY), Corner(MaxX, MaxY), Corner(MinX, MaxY)];
    }
}
