namespace SatisfactoryLedger.PipeProbe;

internal sealed record ReachScenario(
    string Name,
    double OutputLiftMetres,
    bool UseMaxPumpLift,
    bool UnpoweredPumpsLift)
{
    public static readonly ReachScenario Today = new("today (BR-A22)", 10, false, true);

    public static readonly ReachScenario Design = new("design", 10, false, true);

    public static ReachScenario Max(bool unpoweredPumpsLift = true) => new("max", 11, true, unpoweredPumpsLift);
}
