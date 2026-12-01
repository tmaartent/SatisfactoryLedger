namespace SatisfactoryLedger.PipeProbe;

/// <summary>One way to estimate how high fluid reaches (BR-A22), to set the rules' variants side by side.</summary>
/// <param name="Name">How the report names it.</param>
/// <param name="OutputLiftMetres">What a machine's or extractor's fluid output lifts: 10 m today, 12 m at the max (rule 10).</param>
/// <param name="UseMaxPumpLift">A pump's max head lift (<c>mMaxPressure</c>) instead of its design head lift.</param>
/// <param name="UnpoweredPumpsLift">Whether a pump with no power line still lifts: today it does; by rule 6 it lifts 0 m.</param>
/// <param name="BufferFill">How much head lift fluid buffers give (rule 18).</param>
internal sealed record ReachScenario(
    string Name,
    double OutputLiftMetres,
    bool UseMaxPumpLift,
    bool UnpoweredPumpsLift,
    BufferFill BufferFill)
{
    /// <summary>BR-A22 as the app has it now.</summary>
    public static readonly ReachScenario Today = new("today (BR-A22)", 10, false, true, BufferFill.None);

    /// <summary>The design head lift, with rule 18's buffer lift: above it a piece is near the limit (rule 10).</summary>
    public static ReachScenario Design(BufferFill bufferFill) => new("design", 10, false, true, bufferFill);

    /// <summary>
    /// The max head lift, with rule 18's buffer lift: above it a piece is short of head lift (rule 10). Rule 6 asks what
    /// is lost when unpowered pumps lift 0 m.
    /// </summary>
    public static ReachScenario Max(BufferFill bufferFill, bool unpoweredPumpsLift = true) =>
        new("max", 12, true, unpoweredPumpsLift, bufferFill);
}
