namespace SatisfactoryLedger.PipeProbe;

/// <summary>
/// How high fluid reaches in each piece, as BR-A22's <c>HeadLift.Reaches</c> walks it, with what each scenario changes:
/// the lift of an output and of a pump, pumps without power, fluid buffers as sources, one-way valves. A copy for the
/// probe: the spec puts the changes into the domain.
/// </summary>
internal static class PipeReach
{
    /// <summary>
    /// Per piece some source feeds, how high fluid reaches there, in metres. Pieces of networks that carry a gas are left
    /// out, as are pieces nothing feeds. <paramref name="leaveOut"/> names buffers not to count as a source.
    /// </summary>
    public static Dictionary<string, double> Reaches(PipeWorld world, ReachScenario scenario, IReadOnlySet<string> carryingGas, string? leaveOut = null)
    {
        IReadOnlyDictionary<string, decimal> designLifts = (world.Snapshot.Pumps ?? []).ToDictionary(pump => pump.Id, pump => pump.HeadLiftMetres, StringComparer.Ordinal);
        Dictionary<string, double> reaches = new(StringComparer.Ordinal);
        Queue<(string Piece, double Reach, string? From)> flowing = new();

        foreach ((string pipe, string building) in world.Feeds.Where(feed => world.IsFluidOutput(feed.Building)))
        {
            flowing.Enqueue((pipe, world.EndBeside(pipe, building) + scenario.OutputLiftMetres, null));
        }

        if (scenario.BufferFill is not BufferFill.None)
        {
            foreach (var buffer in world.Pieces.Values.Where(piece => piece.Kind == World.Domain.LogisticsKind.FluidBuffer && piece.Id != leaveOut))
            {
                double fill = scenario.BufferFill == BufferFill.Full ? 1 : world.FillOf(buffer) ?? 0;
                flowing.Enqueue((buffer.Id, PipeWorld.TopOf(buffer) + (fill * BufferHeight(buffer.ClassName)), null));
            }
        }

        while (flowing.TryDequeue(out (string Piece, double Reach, string? From) next))
        {
            if (!world.Pieces.TryGetValue(next.Piece, out var piece)
                || carryingGas.Contains(next.Piece)
                || (OneWay(piece, scenario) && piece.PumpsInto == next.From && next.From is not null)
                || (reaches.TryGetValue(next.Piece, out double reached) && reached >= next.Reach))
            {
                continue;
            }

            reaches[next.Piece] = next.Reach;
            if (OneWay(piece, scenario) && piece.PumpsInto is { } outlet)
            {
                double lift = PipeWorld.IsPump(piece) ? LiftOf(piece, scenario, designLifts) : 0;
                flowing.Enqueue((outlet, Math.Max(next.Reach, PipeWorld.TopOf(piece) + lift), piece.Id));
                continue;
            }

            foreach (string other in world.Touching[next.Piece])
            {
                flowing.Enqueue((other, next.Reach, piece.Id));
            }
        }

        return reaches;
    }

    /// <summary>How high a fluid buffer is: 8 m for a fluid buffer, 12 m for an industrial one (rule 17 of the Pipeline Manual).</summary>
    public static double BufferHeight(string className) => className == "Build_IndustrialTank_C" ? 12 : 8;

    /// <summary>
    /// The pieces of the networks that carry gas: a network holds one fluid, so a gas in any of its pieces at save time
    /// says it, as BR-A22 has it.
    /// </summary>
    public static HashSet<string> CarryingGas(PipeWorld world) =>
    [
        .. world.Networks.Where(network => network.Any(id => world.Pieces[id].Contents?.Keys.Any(world.Gases.Contains) == true)).SelectMany(network => network),
    ];

    private static bool OneWay(World.Snapshots.BuildableDocument piece, ReachScenario scenario) =>
        PipeWorld.IsPump(piece) || (scenario.ValvesOneWay && PipeWorld.IsValve(piece));

    private static double LiftOf(World.Snapshots.BuildableDocument pump, ReachScenario scenario, IReadOnlyDictionary<string, decimal> designLifts)
    {
        if (!scenario.UnpoweredPumpsLift && pump.HasPowerConnection == false)
        {
            return 0;
        }

        return scenario.UseMaxPumpLift
            ? ProbeCatalog.PumpMaxLift.GetValueOrDefault(pump.ClassName)
            : (double)designLifts.GetValueOrDefault(pump.ClassName);
    }
}
