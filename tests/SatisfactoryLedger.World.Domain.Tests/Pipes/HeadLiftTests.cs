using SatisfactoryLedger.World.Domain.Pipes;

namespace SatisfactoryLedger.World.Domain.Tests.Pipes;

[Trait("Rule", "BR-A22")]
public class HeadLiftTests
{
    private static readonly BuildableId A = BuildableId.Of("a");
    private static readonly BuildableId B = BuildableId.Of("b");
    private static readonly BuildableId C = BuildableId.Of("c");
    private static readonly BuildableId Pump = BuildableId.Of("pump");

    private static IReadOnlyDictionary<BuildableId, double> Reaches(
        IEnumerable<PipePiece> pieces, IEnumerable<(BuildableId, BuildableId)> links, params FluidOutput[] outputs) =>
        HeadLift.Reaches([.. pieces], links, outputs);

    [Fact]
    public void A_fluid_output_lifts_fluid_ten_metres_above_where_its_pipe_starts()
    {
        var reaches = Reaches([new PipePiece(A, TopMetres: 8)], [], new FluidOutput(A, PipeEndHeightMetres: 3));

        Assert.Equal(13, reaches[A]);
    }

    [Fact]
    public void Fluid_reaches_as_high_along_every_pipe_it_flows_through()
    {
        var reaches = Reaches([new PipePiece(A, 3), new PipePiece(B, 0), new PipePiece(C, 25)], [(A, B), (B, C)], new FluidOutput(A, 3));

        Assert.Equal((13, 13), (reaches[B], reaches[C]));
    }

    [Fact]
    public void A_pump_lifts_fluid_its_head_lift_above_itself()
    {
        PipePiece pump = new(Pump, TopMetres: 30, new PumpLift(HeadLiftMetres: 20, Outlet: B));

        var reaches = Reaches([new PipePiece(A, 0), pump, new PipePiece(B, 45)], [(A, Pump), (Pump, B)], new FluidOutput(A, 0));

        Assert.Equal(50, reaches[B]);
    }

    [Fact]
    public void A_fluid_buffer_lifts_nothing_of_its_own()
    {
        var reaches = HeadLift.Reaches([new PipePiece(A, TopMetres: 8), new PipePiece(B, 2)], [(A, B)], [], HeadLiftAt.Max);

        Assert.Empty(reaches);
    }

    [Fact]
    public void At_the_max_head_lift_a_fluid_output_lifts_fluid_eleven_metres()
    {
        var reaches = HeadLift.Reaches([new PipePiece(A, 8)], [], [new FluidOutput(A, 3)], HeadLiftAt.Max);

        Assert.Equal(14, reaches[A], 6);
    }

    [Fact]
    public void At_the_max_head_lift_a_pump_lifts_a_tenth_more_than_its_design_head_lift()
    {
        PipePiece pump = new(Pump, TopMetres: 30, new PumpLift(HeadLiftMetres: 50, Outlet: B));

        var reaches = HeadLift.Reaches([new PipePiece(A, 0), pump, new PipePiece(B, 70)], [(A, Pump), (Pump, B)], [new FluidOutput(A, 0)], HeadLiftAt.Max);

        Assert.Equal(85, reaches[B], 6);
    }

    [Fact]
    public void A_pumps_head_lift_does_not_add_to_what_is_left_of_the_fluid_outputs()
    {
        PipePiece pump = new(Pump, TopMetres: 0, new PumpLift(20, Outlet: B));

        var reaches = Reaches([new PipePiece(A, 0), pump, new PipePiece(B, 0)], [(A, Pump), (Pump, B)], new FluidOutput(A, 0));

        Assert.Equal(20, reaches[B]);
    }

    [Fact]
    public void Past_a_pump_fluid_still_reaches_as_high_as_before_it_when_that_is_higher()
    {
        PipePiece pump = new(Pump, TopMetres: 0, new PumpLift(20, Outlet: B));

        var reaches = Reaches([new PipePiece(A, 40), pump, new PipePiece(B, 0)], [(A, Pump), (Pump, B)], new FluidOutput(A, 40));

        Assert.Equal(50, reaches[B]);
    }

    [Fact]
    public void A_pump_does_not_pass_fluid_back_against_its_direction()
    {
        PipePiece pump = new(Pump, TopMetres: 0, new PumpLift(20, Outlet: B));

        var reaches = Reaches([new PipePiece(A, 0), pump, new PipePiece(B, 0)], [(A, Pump), (Pump, B)], new FluidOutput(B, 0));

        Assert.False(reaches.ContainsKey(A));
    }

    [Fact]
    public void A_pump_whose_direction_is_not_known_passes_fluid_both_ways_without_lifting_it()
    {
        PipePiece pump = new(Pump, TopMetres: 0, Lift: null);

        var reaches = Reaches([new PipePiece(A, 0), pump, new PipePiece(B, 0)], [(A, Pump), (Pump, B)], new FluidOutput(B, 0));

        Assert.Equal(10, reaches[A]);
    }

    [Fact]
    public void Where_two_fluid_outputs_feed_a_pipe_the_higher_reach_counts()
    {
        var reaches = Reaches([new PipePiece(A, 0), new PipePiece(B, 0)], [(A, B)], new FluidOutput(A, 0), new FluidOutput(B, 6));

        Assert.Equal(16, reaches[A]);
    }

    [Fact]
    public void Gas_needs_no_head_lift_so_a_pipe_carrying_gas_has_no_reach()
    {
        var reaches = Reaches([new PipePiece(A, 0, CarriesGas: true), new PipePiece(B, 0, CarriesGas: true)], [(A, B)], new FluidOutput(A, 0));

        Assert.Empty(reaches);
    }

    [Fact]
    public void A_pipe_no_fluid_output_feeds_has_no_reach()
    {
        var reaches = Reaches([new PipePiece(A, 0), new PipePiece(B, 0)], [], new FluidOutput(A, 0));

        Assert.False(reaches.ContainsKey(B));
    }

    private static PieceHeadLift? StatusOfAPipeWithItsTopAt(double topMetres) =>
        HeadLift.Statuses([new PipePiece(A, topMetres)], [], [new FluidOutput(A, PipeEndHeightMetres: 0)]).GetValueOrDefault(A);

    [Fact]
    public void A_pipe_whose_top_is_under_the_design_head_lift_is_within_head_lift_with_the_metres_to_spare()
    {
        Assert.Equal(new PieceHeadLift(HeadLiftStatus.WithinHeadLift, 3.5), StatusOfAPipeWithItsTopAt(6.5));
    }

    [Fact]
    public void A_pipe_whose_top_is_between_the_design_and_the_max_head_lift_is_near_the_limit_with_the_height_left_under_the_max()
    {
        Assert.Equal(new PieceHeadLift(HeadLiftStatus.NearTheLimit, 0.5), StatusOfAPipeWithItsTopAt(10.5));
    }

    [Fact]
    public void A_pipe_whose_top_is_above_the_max_head_lift_is_short_of_head_lift_with_the_metres_above_the_max()
    {
        Assert.Equal(new PieceHeadLift(HeadLiftStatus.ShortOfHeadLift, 4), StatusOfAPipeWithItsTopAt(15));
    }

    [Theory]
    [InlineData(10.05, HeadLiftStatus.WithinHeadLift)]
    [InlineData(10.06, HeadLiftStatus.NearTheLimit)]
    [InlineData(11.05, HeadLiftStatus.NearTheLimit)]
    [InlineData(11.06, HeadLiftStatus.ShortOfHeadLift)]
    public void A_top_up_to_five_centimetres_above_a_limit_counts_as_under_it(double topMetres, HeadLiftStatus status)
    {
        Assert.Equal(status, StatusOfAPipeWithItsTopAt(topMetres)?.Status);
    }

    [Fact]
    public void A_top_just_above_the_design_head_lift_has_nothing_to_spare()
    {
        Assert.Equal(0, StatusOfAPipeWithItsTopAt(10.05)?.Metres);
    }

    [Fact]
    public void A_top_just_above_the_max_head_lift_has_no_height_left()
    {
        Assert.Equal(0, StatusOfAPipeWithItsTopAt(11.05)?.Metres);
    }

    [Fact]
    public void A_pipe_carrying_gas_has_no_head_lift_status()
    {
        var statuses = HeadLift.Statuses([new PipePiece(A, 0, CarriesGas: true)], [], [new FluidOutput(A, 0)]);

        Assert.Empty(statuses);
    }

    [Fact]
    public void A_pipe_no_fluid_reaches_has_no_head_lift_status()
    {
        var statuses = HeadLift.Statuses([new PipePiece(A, 0), new PipePiece(B, 0)], [], [new FluidOutput(A, 0)]);

        Assert.False(statuses.ContainsKey(B));
    }
}
