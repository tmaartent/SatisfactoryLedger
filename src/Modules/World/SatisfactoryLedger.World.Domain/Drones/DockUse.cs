using SatisfactoryLedger.SharedKernel;

namespace SatisfactoryLedger.World.Domain.Drones;

public sealed record DockUse(int Drones, Rate DockedSecondsPerMinute, IReadOnlyList<DroneWithoutASpeed> WithoutASpeed)
{
    private const decimal DockedSecondsPerVisit = 51;
    private const decimal RoundTripSecondsBesidesCruising = 102;
    private const int SecondsInAMinute = 60;

    public double Percent => DockedSecondsPerMinute.ToDouble() / SecondsInAMinute * 100;

    public bool IsCrowded => DockedSecondsPerMinute > Rate.PerMinute(SecondsInAMinute);

    public bool IsChecked => WithoutASpeed.Count == 0 || IsCrowded;

    public static Rate DockedSecondsPerMinuteOf(DroneRoute route, decimal metresPerSecond)
    {
        ArgumentNullException.ThrowIfNull(route);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(metresPerSecond);
        return Rate.FromRecipe(
            DockedSecondsPerVisit * metresPerSecond,
            RoundTripSecondsBesidesCruising * metresPerSecond + 2 * route.DistanceMetres);
    }
}
