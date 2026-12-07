using SatisfactoryLedger.World.Domain;

namespace SatisfactoryLedger.World.SaveFile;

internal static class DroneRoutes
{
    public static SavedDroneRoute? Of(SavedPosition home, (BuildableId Id, SavedPosition Position)? paired, IReadOnlyCollection<float> tripSeconds)
    {
        if (paired is not { } other)
        {
            return null;
        }

        double dx = other.Position.X - home.X;
        double dy = other.Position.Y - home.Y;
        decimal metres = Math.Round((decimal)Math.Sqrt(dx * dx + dy * dy) / 100, 2);
        decimal? seconds = tripSeconds.Count == 0 ? null : Math.Round(tripSeconds.Select(trip => (decimal)trip).Average(), 2);
        return new SavedDroneRoute(other.Id, metres, seconds > 0 ? seconds : null);
    }
}
