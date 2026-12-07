namespace SatisfactoryLedger.PipeProbe;

internal static class PipeReach
{
    public static Dictionary<string, double> Reaches(PipeWorld world, ReachScenario scenario, IReadOnlySet<string> carryingGas)
    {
        IReadOnlyDictionary<string, decimal> designLifts = (world.Snapshot.Pumps ?? []).ToDictionary(pump => pump.Id, pump => pump.HeadLiftMetres, StringComparer.Ordinal);
        Dictionary<string, double> reaches = new(StringComparer.Ordinal);
        Queue<(string Piece, double Reach, string? From)> flowing = new();

        foreach ((string pipe, string building) in world.Feeds.Where(feed => world.IsFluidOutput(feed.Building)))
        {
            flowing.Enqueue((pipe, world.EndBeside(pipe, building) + scenario.OutputLiftMetres, null));
        }

        while (flowing.TryDequeue(out (string Piece, double Reach, string? From) next))
        {
            if (!world.Pieces.TryGetValue(next.Piece, out var piece)
                || carryingGas.Contains(next.Piece)
                || (PipeWorld.IsPump(piece) && piece.PumpsInto == next.From && next.From is not null)
                || (reaches.TryGetValue(next.Piece, out double reached) && reached >= next.Reach))
            {
                continue;
            }

            reaches[next.Piece] = next.Reach;
            if (PipeWorld.IsPump(piece) && piece.PumpsInto is { } outlet)
            {
                flowing.Enqueue((outlet, Math.Max(next.Reach, PipeWorld.TopOf(piece) + LiftOf(world, piece, scenario, designLifts)), piece.Id));
                continue;
            }

            foreach (string other in world.Touching[next.Piece])
            {
                flowing.Enqueue((other, next.Reach, piece.Id));
            }
        }

        return reaches;
    }

    public static double BufferHeightMetres(string className) => className == "Build_IndustrialTank_C" ? 12 : 8;

    public static HashSet<string> CarryingGas(PipeWorld world) =>
    [
        .. world.Networks.Where(network => network.Any(id => world.Pieces[id].Contents?.Keys.Any(world.Gases.Contains) == true)).SelectMany(network => network),
    ];

    private static double LiftOf(PipeWorld world, World.Snapshots.BuildableDocument pump, ReachScenario scenario, IReadOnlyDictionary<string, decimal> designLifts)
    {
        if (!scenario.UnpoweredPumpsLift && pump.HasPowerConnection == false)
        {
            return 0;
        }

        return scenario.UseMaxPumpLift
            ? world.Catalog.PumpMaxLift.GetValueOrDefault(pump.ClassName)
            : (double)designLifts.GetValueOrDefault(pump.ClassName);
    }
}
