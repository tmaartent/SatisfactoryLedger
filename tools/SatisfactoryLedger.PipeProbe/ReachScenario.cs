namespace SatisfactoryLedger.PipeProbe;

/// <summary>One way to estimate how high fluid reaches (BR-A22), to set the rules' variants side by side.</summary>
/// <param name="Name">How the report names it.</param>
/// <param name="OutputLiftMetres">What a machine's or extractor's fluid output lifts: 10 m today, 11 m at the max (rule 10).</param>
/// <param name="UseMaxPumpLift">A pump's max head lift (<c>mMaxPressure</c>) instead of its design head lift.</param>
/// <param name="UnpoweredPumpsLift">Whether a pump with no power line still lifts: today it does; by rule 6 it lifts 0 m.</param>
internal sealed record ReachScenario(
    string Name,
    double OutputLiftMetres,
    bool UseMaxPumpLift,
    bool UnpoweredPumpsLift)
{
    /// <summary>BR-A22 at the design head lift, as the app had it before #151.</summary>
    public static readonly ReachScenario Today = new("today (BR-A22)", 10, false, true);

    /// <summary>The design head lift: above it a piece is near the limit (rule 10).</summary>
    public static readonly ReachScenario Design = new("design", 10, false, true);

    /// <summary>
    /// The max head lift, 10 % above the design (#129): above it a piece is short of head lift (rule 10). Rule 6 asks what
    /// is lost when unpowered pumps lift 0 m. A fluid buffer adds no reach: once its pipe is full it feeds over a rise, but
    /// the save can't show whether it was (#129).
    /// </summary>
    public static ReachScenario Max(bool unpoweredPumpsLift = true) => new("max", 11, true, unpoweredPumpsLift);
}
