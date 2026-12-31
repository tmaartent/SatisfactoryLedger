using SatisfactoryLedger.World.Domain.Foundations;

using static SatisfactoryLedger.World.Domain.Tests.Foundations.Pieces;

namespace SatisfactoryLedger.World.Domain.Tests.Foundations;

[Trait("Rule", "BR-W15")]
public class OwnersOfSlabsTests
{
    private const int SeedOfTheShuffle = 553;

    private static readonly Guid Iron = Guid.Parse("019ac000-0000-7000-8000-000000000001");

    private static readonly Guid Copper = Guid.Parse("019ac000-0000-7000-8000-000000000002");

    private static StandingMachine Machine(Guid? factory, double x = 0, double y = 0, double feet = 0, double turned = 0)
    {
        (double sin, double cos) = Math.SinCos(turned * Math.PI / 180);
        (double X, double Y) Corner(double along, double across) => (x + (along * cos) - (across * sin), y + (along * sin) + (across * cos));
        return new StandingMachine(BuildableId.Of("machine"), factory, [Corner(500, 200), Corner(-500, 200), Corner(-500, -200), Corner(500, -200)], feet);
    }

    private static IReadOnlyList<Guid?> OwnersOf(FoundationPiece[] pieces, params StandingMachine[] machines) => Slabs.Of(pieces).OwnersAmong(machines);

    [Fact]
    public void A_roof_over_the_machines_of_one_factory_belongs_to_it()
    {
        Assert.Equal([Iron], OwnersOf([Foundation(top: 1000)], Machine(Iron)));
    }

    [Fact]
    public void A_slab_belongs_to_the_factory_below_it_however_far_down()
    {
        Assert.Equal([Iron], OwnersOf([Foundation(top: 90_000)], Machine(Iron)));
    }

    [Fact]
    public void A_machine_partly_under_a_slab_is_below_it_and_one_beside_it_is_not()
    {
        Assert.Equal([Iron], OwnersOf([Foundation(top: 1000)], Machine(Iron, x: 880)));
        Assert.Equal([null], OwnersOf([Foundation(top: 1000)], Machine(Iron, x: 900)));
    }

    [Fact]
    public void The_slab_a_factory_stands_on_with_none_of_its_machines_below_is_its_ground_and_belongs_to_none()
    {
        Assert.Equal([null], OwnersOf([Foundation()], Machine(Iron)));
    }

    [Fact]
    public void A_deck_with_machines_of_one_factory_on_it_and_below_it_belongs_to_that_factory()
    {
        Assert.Equal([Iron], OwnersOf([Foundation(top: 1000)], Machine(Iron), Machine(Iron, feet: 1000)));
    }

    [Fact]
    public void A_deck_with_another_factorys_machines_on_it_belongs_to_none_also_when_they_stand_on_it_partly()
    {
        Assert.Equal([null], OwnersOf([Foundation(top: 1000)], Machine(Iron), Machine(Copper, feet: 1000)));
        Assert.Equal([null], OwnersOf([Foundation(top: 1000)], Machine(Iron), Machine(Copper, x: 880, feet: 1000)));
        Assert.Equal([null], OwnersOf([Foundation(top: 1000)], Machine(Iron), Machine(Iron, feet: 1000), Machine(Copper, feet: 1000)));
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(90, false)]
    public void A_machine_stands_on_the_ground_its_footprint_covers_turned_as_it_is(double turned, bool standsOnIt)
    {
        StandingMachine beside = Machine(Copper, x: 700, feet: 1000, turned: turned);

        Assert.Equal([standsOnIt ? null : Iron], OwnersOf([Foundation(top: 1000)], Machine(Iron), beside));
    }

    [Fact]
    public void A_machine_turned_askew_does_not_stand_on_a_slab_that_only_the_box_around_it_reaches()
    {
        StandingMachine pastTheCorner = Machine(Copper, x: 720, y: 720, feet: 1000, turned: -45);

        Assert.Equal([Iron], OwnersOf([Foundation(top: 1000)], Machine(Iron), pastTheCorner));
    }

    [Fact]
    public void Feet_up_to_5_cm_off_the_top_rest_on_a_slab()
    {
        Assert.Equal([null], OwnersOf([Foundation(top: 1000)], Machine(Iron), Machine(Copper, feet: 995)));
        Assert.Equal([null], OwnersOf([Foundation(top: 1000)], Machine(Iron), Machine(Copper, feet: 1005)));
        Assert.Equal([Iron], OwnersOf([Foundation(top: 1000)], Machine(Iron), Machine(Copper, feet: 1006)));
    }

    [Fact]
    public void A_machine_on_a_slab_is_not_below_it_too_where_it_rises_a_little_under_the_same_machine()
    {
        FoundationPiece[] rising = [Foundation(x: -800, top: 996), Foundation(top: 1001), Foundation(x: 800, top: 1006)];

        Assert.Equal([null], OwnersOf(rising, Machine(Iron, feet: 996)));
    }

    [Fact]
    public void A_slab_without_machines_on_it_belongs_to_none_when_two_factories_are_below()
    {
        FoundationPiece[] deck = [Foundation(top: 1000), Foundation(x: 800, top: 1000)];

        Assert.Equal([null], OwnersOf(deck, Machine(Iron), Machine(Copper, x: 1000)));
    }

    [Fact]
    public void A_deck_over_two_factories_belongs_to_the_one_that_alone_has_machines_on_it()
    {
        FoundationPiece[] deck = [Foundation(top: 1000), Foundation(x: 800, top: 1000)];

        Assert.Equal([Iron], OwnersOf(deck, Machine(Iron), Machine(Copper, x: 1000), Machine(Iron, feet: 1000)));
    }

    [Fact]
    public void Machines_of_no_factory_change_nothing_on_a_slab_or_below_it()
    {
        Assert.Equal([Iron], OwnersOf([Foundation(top: 1000)], Machine(Iron), Machine(null), Machine(null, feet: 1000)));
        Assert.Equal([null], OwnersOf([Foundation(top: 1000)], Machine(null)));
    }

    [Fact]
    public void A_slab_without_machines_on_it_belongs_to_the_factory_of_the_slab_lying_directly_on_it()
    {
        FoundationPiece[] twoLayers = [Foundation(top: 1000), Foundation(top: 1400)];

        Assert.Equal([Iron, Iron], OwnersOf(twoLayers, Machine(Iron), Machine(Copper, x: 600), Machine(Iron, feet: 1400)));
        Assert.Equal([Iron, null], OwnersOf(twoLayers, Machine(Iron), Machine(Copper, feet: 1400)));
    }

    [Fact]
    public void A_loose_foundation_on_a_roof_belongs_to_none_and_leaves_the_roof_to_the_factory_below_it()
    {
        FoundationPiece[] roofWithAPieceOnItsFarEnd = [Foundation(top: 1000), Foundation(x: 800, top: 1000), Foundation(x: 800, top: 1100, thickness: 100)];

        Assert.Equal([Iron, null], OwnersOf(roofWithAPieceOnItsFarEnd, Machine(Iron, x: -200)));
    }

    [Fact]
    public void Of_the_slabs_lying_on_it_only_those_that_belong_to_a_factory_decide()
    {
        FoundationPiece[] underTwoSlabs =
        [
            Foundation(top: 1000), Foundation(x: 800, top: 1000), Foundation(x: 1600, top: 1000), Foundation(x: 2400, top: 1000),
            Foundation(top: 1100, thickness: 100),
            Foundation(x: 1600, top: 1100, thickness: 100), Foundation(x: 2400, top: 1100, thickness: 100),
        ];

        Assert.Equal([Iron, Iron, null], OwnersOf(underTwoSlabs, Machine(Iron), Machine(Copper, x: 800, turned: 90)));
    }

    [Fact]
    public void Of_three_layers_the_lowest_belongs_to_what_the_highest_belongs_to()
    {
        FoundationPiece[] threeLayers = [Foundation(top: 1000), Foundation(top: 1100, thickness: 100), Foundation(top: 1500)];

        Assert.Equal([Iron, Iron, Iron], OwnersOf(threeLayers, Machine(Iron), Machine(Copper, x: 600), Machine(Iron, feet: 1500)));
    }

    [Theory]
    [InlineData(0, 1450)]
    [InlineData(800, 1400)]
    public void A_slab_higher_up_or_only_beside_it_does_not_lie_on_it(double x, double top)
    {
        FoundationPiece[] pieces = [Foundation(top: 1000), Foundation(x: x, top: top)];

        Assert.Equal(Iron, OwnersOf(pieces, Machine(Iron), Machine(Copper, x: x, feet: top))[0]);
    }

    [Fact]
    public void Of_two_slabs_lying_on_it_the_one_over_most_of_its_foundations_decides()
    {
        FoundationPiece[] pieces =
        [
            Foundation(top: 1000), Foundation(x: 800, top: 1000), Foundation(x: 1600, top: 1000), Foundation(x: 2400, top: 1000),
            Foundation(top: 1400), Foundation(x: 1600, top: 1400), Foundation(x: 2400, top: 1400),
        ];

        Assert.Equal([Iron, Copper, Iron], OwnersOf(pieces, Machine(Iron, x: 2000), Machine(Copper)));
    }

    [Fact]
    public void A_deck_shifted_by_half_a_foundation_counts_once_for_each_foundation_it_lies_on()
    {
        FoundationPiece[] below = [.. from column in Enumerable.Range(0, 8) from row in Enumerable.Range(0, 3) select Foundation(x: column * 800, y: row * 800, top: 1000)];
        FoundationPiece[] shiftedOverNine =
            [.. from column in Enumerable.Range(0, 2) from row in Enumerable.Range(0, 2) select Foundation(x: 400 + (column * 800), y: 400 + (row * 800), top: 1400)];
        FoundationPiece[] alignedOverTwelve =
            [.. from column in Enumerable.Range(4, 4) from row in Enumerable.Range(0, 3) select Foundation(x: column * 800, y: row * 800, top: 1400)];

        Assert.Equal(
            [Copper, Iron, Copper],
            OwnersOf([.. below, .. shiftedOverNine, .. alignedOverTwelve], Machine(Iron, x: 800, y: 800), Machine(Copper, x: 4800, y: 800)));
    }

    [Theory]
    [InlineData(100, 400)]
    [InlineData(400, 100)]
    public void Of_two_slabs_lying_on_as_many_of_its_foundations_the_lowest_decides(double overIron, double overCopper)
    {
        FoundationPiece[] pieces =
        [
            Foundation(top: 1000), Foundation(x: 800, top: 1000), Foundation(x: 1600, top: 1000),
            Foundation(top: 1000 + overIron, thickness: overIron), Foundation(x: 1600, top: 1000 + overCopper, thickness: overCopper),
        ];

        Assert.Equal(overIron < overCopper ? Iron : Copper, OwnersOf(pieces, Machine(Iron), Machine(Copper, x: 1800))[0]);
    }

    [Fact]
    public void A_ramp_belongs_to_the_factory_of_the_slab_it_goes_with()
    {
        var slabs = Slabs.Of([Ramp(x: -800, foot: 1000), Foundation(top: 1000)]);

        Assert.Equal(Iron, slabs.OwnersAmong([Machine(Iron)])[slabs.OfEachPiece[0]!.Value]);
    }

    [Fact]
    public void A_quarter_pipe_belongs_to_no_factory()
    {
        var slabs = Slabs.Of([QuarterPipe(top: 1000)]);

        Assert.Equal([null], slabs.OfEachPiece);
        Assert.Empty(slabs.OwnersAmong([Machine(Iron)]));
    }

    [Fact]
    public void The_same_pieces_and_machines_give_the_same_owners_whatever_their_order()
    {
        FoundationPiece[] pieces =
        [
            Foundation(), Foundation(x: 800), Foundation(x: 1600), Foundation(top: 1000), Foundation(x: 800, top: 1000), Foundation(x: 1600, top: 1400),
            Foundation(top: 1400), Foundation(top: 2400), Foundation(x: 800, top: 2400), Foundation(x: 5000, top: 1000), Ramp(x: 5800, foot: 1000), QuarterPipe(y: 800),
        ];
        StandingMachine[] machines =
        [
            Machine(Iron), Machine(Copper, x: 1600), Machine(Iron, feet: 1400), Machine(Copper, x: 5000), Machine(null, x: 800, feet: 1000), Machine(Copper, x: 1600, feet: 1400),
        ];
        IReadOnlyList<Guid?> owners = OwnersOf(pieces, machines);
        Assert.Contains(Iron, owners);
        Assert.Contains(Copper, owners);
        Assert.Contains(null, owners);
        var random = new Random(SeedOfTheShuffle);

        for (int time = 0; time < 20; time++)
        {
            random.Shuffle(pieces);
            random.Shuffle(machines);

            Assert.Equal(owners, OwnersOf(pieces, machines));
        }
    }
}
