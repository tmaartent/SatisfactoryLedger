using SatisfactoryLedger.World.Domain.Foundations;

using static SatisfactoryLedger.World.Domain.Tests.Foundations.Pieces;

namespace SatisfactoryLedger.World.Domain.Tests.Foundations;

[Trait("Rule", "BR-W16")]
public class FloorsTests
{
    private const int Side = 800;

    private const int SeedOfTheShuffle = 554;

    private static readonly FoundationPiece[] Ground = Deck(top: 0);

    private static readonly StandingMachine[] AtTheCorners =
        [Machine("north west"), Machine("north east", x: 3 * Side), Machine("south west", y: 2 * Side), Machine("south east", x: 3 * Side, y: 2 * Side)];

    private static FoundationPiece[] Deck(double top, int along = 4, int deep = 3, double x = 0, double y = 0) =>
    [
        .. from column in Enumerable.Range(0, along)
           from row in Enumerable.Range(0, deep)
           select Foundation(x + (column * Side), y + (row * Side), top, thickness: 100),
    ];

    private static StandingMachine Machine(string id, double x = 0, double y = 0, double feet = 0) => new(
        BuildableId.Of(id), Factory: null, [(x - 400, y - 400), (x + 400, y - 400), (x + 400, y + 400), (x - 400, y + 400)], feet);

    private static LineInPlace Belt(params (double X, double Y, double Z)[] places) => new(LogisticsKind.Belt, places);

    private static FactoryInPlace Factory(params StandingMachine[] raised) => new([.. AtTheCorners, .. raised], [], []);

    private static FloorsOfAFactory FloorsOf(FactoryInPlace factory, params FoundationPiece[][] decks) => Slabs.Of([.. decks.SelectMany(deck => deck)]).FloorsOf(factory);

    private static IEnumerable<double> HeightsOf(FactoryInPlace factory, params FoundationPiece[][] decks) =>
        FloorsOf(factory, decks).FromTheBottomUp.Select(floor => floor.Height);

    private static IEnumerable<string> BuildingsOf(Floor floor) => floor.Buildings.Select(building => building.Id);

    [Fact]
    public void A_floor_starts_at_each_slab_with_machines_of_the_factory_the_ground_slab_included()
    {
        Assert.Equal([0, 1000], HeightsOf(Factory(Machine("raised", feet: 1000)), Ground, Deck(top: 1000)));
    }

    [Theory]
    [InlineData(1000)]
    [InlineData(1299)]
    [InlineData(995)]
    public void A_floor_starts_at_a_slab_with_a_line_of_the_factory_on_it_up_to_3_metres_over_it(double height)
    {
        FactoryInPlace factory = Factory() with { Lines = [Belt((100, 100, height))] };

        Assert.Equal([0, 1000], HeightsOf(factory, Ground, Deck(top: 1000)));
    }

    [Theory]
    [InlineData(100, 1301)]
    [InlineData(100, 990)]
    [InlineData(2900, 1050)]
    public void A_line_higher_up_under_the_slab_or_beside_it_starts_no_floor(double x, double height)
    {
        FactoryInPlace factory = Factory(Machine("raised", feet: 2000)) with { Lines = [Belt((x, 100, height))] };

        Assert.Equal([0, 2000], HeightsOf(factory, Ground, Deck(top: 1000), Deck(top: 2000)));
    }

    [Fact]
    public void A_lift_is_on_the_slabs_it_ends_on_and_a_deck_it_passes_through_stays_empty()
    {
        (double, double, double)[] throughTheMiddleDeck = [(100, 100, 100), (100, 100, 1100), (100, 100, 2100)];
        FoundationPiece[][] decks = [Ground, Deck(top: 1000), Deck(top: 2000)];

        FloorsOfAFactory byLift = FloorsOf(Factory() with { Lines = [new LineInPlace(LogisticsKind.Lift, throughTheMiddleDeck)] }, decks);

        Assert.Equal([0, 2000], byLift.FromTheBottomUp.Select(floor => floor.Height));
        Assert.Equal([1, 2], byLift.FromTheBottomUp[1].Slabs);
        Assert.Equal([0, 1000, 2000], HeightsOf(Factory() with { Lines = [Belt(throughTheMiddleDeck)] }, decks));
    }

    [Fact]
    public void A_line_is_on_the_highest_slab_under_it()
    {
        FactoryInPlace factory = Factory() with { Lines = [Belt((100, 100, 1250))] };

        Assert.Equal([0, 1200], HeightsOf(factory, Ground, Deck(top: 1000), Deck(top: 1200)));
    }

    [Fact]
    public void A_floor_starts_at_a_slab_with_a_splitter_or_container_of_the_factory_on_it()
    {
        FactoryInPlace factory = Factory() with { Logistics = [new StandingLogistics(BuildableId.Of("splitter"), 100, 100, 1000)] };

        FloorsOfAFactory floors = FloorsOf(factory, Ground, Deck(top: 1000));

        Assert.Equal([0, 1000], floors.FromTheBottomUp.Select(floor => floor.Height));
        Assert.Equal(["splitter"], BuildingsOf(floors.FromTheBottomUp[1]));
    }

    [Fact]
    public void A_floor_starts_at_least_4_metres_above_the_floor_below()
    {
        Assert.Equal([0, 400], HeightsOf(Factory(Machine("raised", feet: 400)), Ground, Deck(top: 400)));
        Assert.Equal([0, 395], HeightsOf(Factory(Machine("raised", feet: 395)), Ground, Deck(top: 395)));
        Assert.Empty(HeightsOf(Factory(Machine("raised", feet: 394)), Ground, Deck(top: 394)));
    }

    [Fact]
    public void The_4_metres_are_counted_from_the_floor_below_and_not_from_a_slab_in_between()
    {
        FactoryInPlace factory = Factory(Machine("between", feet: 300), Machine("raised", feet: 600));

        Assert.Equal([0, 600], HeightsOf(factory, Ground, Deck(top: 300), Deck(top: 600)));
    }

    [Fact]
    public void A_slab_that_covers_at_least_75_percent_of_the_slab_above_it_starts_a_floor()
    {
        FactoryInPlace factory = Factory(Machine("on the platform", feet: 900), Machine("raised", feet: 2000));

        Assert.Equal([0, 900, 2000], HeightsOf(factory, Ground, Deck(top: 900, along: 3), Deck(top: 2000)));
    }

    [Fact]
    public void A_slab_that_covers_less_is_a_subfloor_and_belongs_to_the_floor_it_stands_over_however_high_it_is()
    {
        FactoryInPlace factory = Factory(Machine("on the platform", feet: 900), Machine("raised", feet: 2000));
        FoundationPiece[] platform = [.. Deck(top: 900, along: 3).SkipLast(1)];

        FloorsOfAFactory floors = FloorsOf(factory, Ground, platform, Deck(top: 2000));

        Assert.Equal([0, 2000], floors.FromTheBottomUp.Select(floor => floor.Height));
        Assert.Equal([0, 1], floors.FromTheBottomUp[0].Slabs);
        Assert.Contains("on the platform", BuildingsOf(floors.FromTheBottomUp[0]));
    }

    private static readonly StandingMachine[] InTwoTowers =
        [.. AtTheCorners, Machine("on the platform", feet: 1500), Machine("on the east floor", x: 7 * Side, feet: 1000), Machine("west top", feet: 2500), Machine("east top", x: 7 * Side, feet: 2500)];

    private static readonly FoundationPiece[][] TwoTowers =
        [Deck(top: 0, along: 10), Deck(top: 1500, along: 2, deep: 2), Deck(top: 1000, x: 6 * Side), Deck(top: 2500), Deck(top: 2500, x: 6 * Side)];

    [Fact]
    public void A_subfloor_goes_with_the_floor_under_it_in_its_own_tower_and_its_buildings_and_lines_follow_it()
    {
        var factory = new FactoryInPlace(InTwoTowers, [new StandingLogistics(BuildableId.Of("splitter on the platform"), 900, 900, 1600)], []);

        FloorsOfAFactory floors = FloorsOf(factory, TwoTowers);

        Assert.Equal([0, 1000, 2500], floors.FromTheBottomUp.Select(floor => floor.Height));
        Assert.Equal([[0, 2], [1], [3, 4]], floors.FromTheBottomUp.Select(floor => floor.Slabs));
        Assert.Contains("on the platform", BuildingsOf(floors.FromTheBottomUp[0]));
        Assert.Contains("splitter on the platform", BuildingsOf(floors.FromTheBottomUp[0]));
        Assert.Equal(["on the east floor"], BuildingsOf(floors.FromTheBottomUp[1]));
    }

    [Fact]
    public void A_subfloor_on_a_subfloor_goes_with_the_floor_under_both()
    {
        var factory = new FactoryInPlace([.. InTwoTowers, Machine("higher platform", feet: 2000)], [], []);

        FloorsOfAFactory floors = FloorsOf(factory, [.. TwoTowers, Deck(top: 2000, along: 2, deep: 2)]);

        Assert.Equal([[0, 2, 3], [1], [4, 5]], floors.FromTheBottomUp.Select(floor => floor.Slabs));
        Assert.Contains("higher platform", BuildingsOf(floors.FromTheBottomUp[0]));
    }

    [Fact]
    public void A_subfloor_over_a_floor_of_its_own_tower_goes_with_that_floor_and_not_with_a_lower_one()
    {
        FloorsOfAFactory floors = FloorsOf(new FactoryInPlace([.. InTwoTowers, Machine("on the west floor", x: 3 * Side, feet: 1000)], [], []), [.. TwoTowers, Deck(top: 1000)]);

        Assert.Equal([[0], [1, 2, 3], [4, 5]], floors.FromTheBottomUp.Select(floor => floor.Slabs));
        Assert.Contains("on the platform", BuildingsOf(floors.FromTheBottomUp[1]));
    }

    [Fact]
    public void A_column_of_single_foundations_beside_a_tower_goes_by_its_height_floor_for_floor()
    {
        FloorsOfAFactory floors = FloorsOf(
            new FactoryInPlace(InTwoTowers, [], []), [.. TwoTowers, Deck(top: 600, along: 1, deep: 1, x: 3 * Side), Deck(top: 1300, along: 1, deep: 1, x: 3 * Side)]);

        Assert.Equal([[0, 1, 4], [2, 3], [5, 6]], floors.FromTheBottomUp.Select(floor => floor.Slabs));
    }

    [Fact]
    public void An_empty_slab_below_the_height_of_a_floor_is_no_part_of_it_to_stand_over()
    {
        FloorsOfAFactory floors = FloorsOf(new FactoryInPlace(InTwoTowers, [], []), [.. TwoTowers, Deck(top: 700)]);

        Assert.Equal([[0, 3], [1, 2], [4, 5]], floors.FromTheBottomUp.Select(floor => floor.Slabs));
    }

    [Fact]
    public void A_subfloor_over_no_floor_goes_by_its_height()
    {
        FloorsOfAFactory floors = FloorsOf(
            new FactoryInPlace([.. InTwoTowers, Machine("on the east ground", x: 7 * Side)], [], []), [Deck(top: 0, x: 6 * Side), .. TwoTowers[1..]]);

        Assert.Equal([[0], [1, 2], [3, 4]], floors.FromTheBottomUp.Select(floor => floor.Slabs));
    }

    [Fact]
    public void A_slab_is_compared_with_the_biggest_slab_above_it_and_not_only_with_the_next()
    {
        FactoryInPlace factory = Factory(Machine("low", feet: 500), Machine("middle", feet: 1000), Machine("raised", feet: 1500));
        FoundationPiece[][] platforms = [Deck(top: 500, along: 2), Deck(top: 1000, along: 2)];

        Assert.Equal([0, 500, 1000, 1500], HeightsOf(factory, [Ground, .. platforms, Deck(top: 1500, along: 2)]));
        Assert.Equal([0, 1500], HeightsOf(factory, [Ground, .. platforms, Deck(top: 1500)]));
    }

    [Fact]
    public void An_empty_roof_makes_a_subfloor_too()
    {
        FactoryInPlace factory = Factory(Machine("low", feet: 500), Machine("raised", feet: 1000));

        Assert.Equal([0, 1000], HeightsOf(factory, Ground, Deck(top: 500, along: 2), Deck(top: 1000), Deck(top: 1500)));
    }

    [Fact]
    public void A_small_slab_with_nothing_bigger_above_it_starts_a_floor()
    {
        Assert.Equal([0, 1000], HeightsOf(Factory(Machine("raised", feet: 1000)), Ground, Deck(top: 1000, along: 2, deep: 2)));
    }

    [Fact]
    public void A_bigger_slab_higher_up_beside_it_is_not_above_it()
    {
        FactoryInPlace factory = Factory(Machine("small", feet: 500), Machine("big", x: 3 * Side, feet: 1000));

        Assert.Equal([0, 500, 1000], HeightsOf(factory, Ground, Deck(top: 500, along: 2, deep: 2), Deck(top: 1000, along: 2, x: 2 * Side)));
    }

    [Fact]
    public void Slabs_within_4_metres_of_each_other_count_together_as_two_towers_under_one_roof()
    {
        FactoryInPlace factory = Factory(Machine("west", feet: 1000), Machine("east", x: 3 * Side, feet: 1300));
        (FoundationPiece[] west, FoundationPiece[] roof) = (Deck(top: 1000, along: 2), Deck(top: 2000));

        FloorsOfAFactory floors = FloorsOf(factory, Ground, west, Deck(top: 1300, along: 2, x: 2 * Side), roof);

        Assert.Equal([0, 1000], floors.FromTheBottomUp.Select(floor => floor.Height));
        Assert.Equal([1, 2], floors.FromTheBottomUp[1].Slabs);
        Assert.Empty(HeightsOf(factory, Ground, west, roof));
        Assert.Empty(HeightsOf(factory, Ground, west, Deck(top: 1400, along: 2, x: 2 * Side), roof));
    }

    [Fact]
    public void Slabs_that_overlap_within_4_metres_count_their_ground_once()
    {
        FactoryInPlace factory = Factory(Machine("low", feet: 1000), Machine("high", feet: 1200), Machine("raised", feet: 2000));

        Assert.Equal([0, 2000], HeightsOf(factory, Ground, Deck(top: 1000, along: 2), Deck(top: 1200, along: 2), Deck(top: 2000)));
    }

    [Fact]
    public void Only_the_part_of_a_slab_inside_the_factory_footprint_counts()
    {
        FactoryInPlace factory = Factory(Machine("middle", feet: 1000), Machine("raised", feet: 2000));

        Assert.Equal([0, 1000, 2000], HeightsOf(factory, Ground, Deck(top: 1000), Deck(top: 2000, along: 12)));
    }

    [Fact]
    public void The_factory_footprint_is_the_outline_around_its_machines_and_not_the_box_around_it()
    {
        FactoryInPlace factory = new([Machine("one"), Machine("other", x: 9 * Side, y: 9 * Side), Machine("raised", feet: 1000)], [], []);
        FoundationPiece[] farFromTheOutline = Deck(top: 2000, x: 7 * Side);

        FloorsOfAFactory floors = FloorsOf(factory, Deck(top: 0, along: 10, deep: 10), Deck(top: 1000, along: 10, deep: 10), farFromTheOutline);

        Assert.Equal([0, 1000], floors.FromTheBottomUp.Select(floor => floor.Height));
        Assert.Null(floors.Roof);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(30)]
    public void A_pillar_or_a_row_of_foundations_starts_no_floor_whatever_way_the_world_is_turned(double degrees)
    {
        FoundationPiece[] Turned(FoundationPiece[] deck) => [.. deck.Select(piece => piece.InAWorldTurned(degrees))];
        FactoryInPlace factory = Factory(Machine("raised", feet: 1000));

        Assert.Empty(HeightsOf(factory, Turned(Ground), Turned(Deck(top: 1000, along: 1, deep: 3))));
        Assert.Equal([0, 1000], HeightsOf(factory, Turned(Ground), Turned(Deck(top: 1000, along: 2, deep: 2))).Select(height => Math.Round(height)));
    }

    [Fact]
    public void A_slab_more_than_15_metres_below_the_lowest_machine_starts_no_floor()
    {
        FloorsOfAFactory FloorsOverAGroundSlabWithABelt(double lowest)
        {
            StandingMachine[] machines = [.. AtTheCorners.Select(machine => machine with { Feet = lowest }), Machine("raised", feet: lowest + 1000)];
            return FloorsOf(new FactoryInPlace(machines, [], [Belt((100, 100, 50))]), Ground, Deck(top: lowest), Deck(top: lowest + 1000));
        }

        Assert.Equal([0, 1500, 2500], FloorsOverAGroundSlabWithABelt(lowest: 1500).FromTheBottomUp.Select(floor => floor.Height));

        FloorsOfAFactory higherUp = FloorsOverAGroundSlabWithABelt(lowest: 1510);
        Assert.Equal([1510, 2510], higherUp.FromTheBottomUp.Select(floor => floor.Height));
        Assert.Equal([1], higherUp.FromTheBottomUp[0].Slabs);
    }

    [Fact]
    public void An_empty_slab_goes_with_the_next_floor_above_it()
    {
        FloorsOfAFactory floors = FloorsOf(Factory(Machine("raised", feet: 1000)), Ground, Deck(top: 500), Deck(top: 900), Deck(top: 1000));

        Assert.Equal([0, 1000], floors.FromTheBottomUp.Select(floor => floor.Height));
        Assert.Equal([1, 2, 3], floors.FromTheBottomUp[1].Slabs);
        Assert.Null(floors.Roof);
    }

    [Fact]
    public void The_empty_slabs_above_the_last_floor_are_the_roof()
    {
        FloorsOfAFactory floors = FloorsOf(Factory(Machine("raised", feet: 1000)), Ground, Deck(top: 1000), Deck(top: 1800), Deck(top: 1900));

        Assert.Equal([0, 1000], floors.FromTheBottomUp.Select(floor => floor.Height));
        Assert.Equal(1800, floors.Roof!.Height);
        Assert.Equal([2, 3], floors.Roof.Slabs);
    }

    [Fact]
    public void A_pillar_goes_with_the_floor_it_stands_on_and_is_no_roof()
    {
        FoundationPiece[][] pillar = [Deck(top: 100, along: 1, deep: 1), Deck(top: 200, along: 1, deep: 1)];

        FloorsOfAFactory floors = FloorsOf(
            Factory(Machine("raised", x: Side, feet: 1000)), [Ground, .. pillar, Deck(top: 1000), Deck(top: 1100, along: 1, deep: 1)]);

        Assert.Equal([0, 1, 2], floors.FromTheBottomUp[0].Slabs);
        Assert.Equal([3, 4], floors.FromTheBottomUp[1].Slabs);
        Assert.Null(floors.Roof);
    }

    [Fact]
    public void A_building_belongs_to_the_floor_its_feet_are_on_and_on_no_slab_goes_by_their_height()
    {
        FactoryInPlace factory = Factory(
            Machine("raised", feet: 1000), Machine("through the slab above", x: Side, feet: 990), Machine("in the air", x: 2 * Side, feet: 1700), Machine("in a hole", y: Side, feet: -500));

        FloorsOfAFactory floors = FloorsOf(factory, Ground, Deck(top: 1000));

        Assert.Equal(["in a hole", "north east", "north west", "south east", "south west", "through the slab above"], BuildingsOf(floors.FromTheBottomUp[0]));
        Assert.Equal(["in the air", "raised"], BuildingsOf(floors.FromTheBottomUp[1]));
    }

    [Fact]
    public void A_floor_and_the_roof_start_at_the_underside_of_their_deck_not_at_that_of_the_layers_below_it()
    {
        FoundationPiece[] thickPieceInTheDeck = [.. Deck(top: 1000).Skip(1), Foundation(top: 1000, thickness: 400)];

        FloorsOfAFactory floors = FloorsOf(Factory(Machine("raised", feet: 1000)), Ground, Deck(top: 900), thickPieceInTheDeck, Deck(top: 2000), Deck(top: 2100));

        Assert.Equal([-100, 900], floors.FromTheBottomUp.Select(floor => floor.Underside));
        Assert.Equal([1, 2], floors.FromTheBottomUp[1].Slabs);
        Assert.Equal((2000, 1900), (floors.Roof!.Height, floors.Roof.Underside));
    }

    [Fact]
    public void A_floor_starts_no_higher_for_a_platform_on_it_or_for_a_second_tower_a_little_higher()
    {
        FloorsOfAFactory floors = FloorsOf(
            Factory(Machine("west", feet: 1000), Machine("east", x: 3 * Side, feet: 1300)),
            Ground, Deck(top: 1000, along: 2), Deck(top: 1300, along: 2, x: 2 * Side));

        Assert.Equal((1000, 900), (floors.FromTheBottomUp[1].Height, floors.FromTheBottomUp[1].Underside));
    }

    [Fact]
    public void A_factory_with_fewer_than_two_floors_has_none_and_no_roof()
    {
        FoundationPiece[] roof = Deck(top: 1000);

        Assert.NotEmpty(HeightsOf(Factory(Machine("raised", feet: 1000)), Ground, roof));
        Assert.Equal(FloorsOfAFactory.None, FloorsOf(Factory(), Ground, roof));
        Assert.Equal(FloorsOfAFactory.None, FloorsOf(Factory(Machine("raised", feet: 1000))));
    }

    [Fact]
    public void The_floors_are_the_same_whatever_the_order_of_pieces_machines_and_lines()
    {
        var shuffle = new Random(SeedOfTheShuffle);
        FoundationPiece[] pieces =
        [
            .. Ground, .. Deck(top: 500, along: 2), .. Deck(top: 1000, along: 2).Select(piece => piece.Turned(90)), .. Deck(top: 1200, along: 2, x: 2 * Side),
            .. Deck(top: 1900), .. Deck(top: 2000), .. Deck(top: 2500, along: 1), .. Deck(top: 3000, deep: 2),
        ];
        FactoryInPlace factory = Factory(Machine("low", feet: 500), Machine("west", feet: 1000), Machine("east", x: 3 * Side, feet: 1200)) with
        {
            Logistics = [new StandingLogistics(BuildableId.Of("splitter"), 100, 100, 500), new StandingLogistics(BuildableId.Of("container"), 900, 100, 2000)],
            Lines = [Belt((100, 100, 2050)), Belt((900, 100, 550))],
        };

        static string Described(IEnumerable<FoundationPiece> of, FactoryInPlace standing)
        {
            FloorsOfAFactory floors = Slabs.Of([.. of]).FloorsOf(standing);
            return string.Join('\n', floors.FromTheBottomUp.Select(floor => $"{floor.Height}: {string.Join(' ', floor.Slabs)}: {string.Join(' ', BuildingsOf(floor))}"))
                + $"\nroof {floors.Roof?.Height}: {string.Join(' ', floors.Roof?.Slabs ?? [])}";
        }

        string inOrder = Described(pieces, factory);
        Assert.StartsWith("0: 0 1: ", inOrder);
        Assert.EndsWith("roof 3000: 7", inOrder);
        for (int time = 0; time < 10; time++)
        {
            Assert.Equal(inOrder, Described(
                pieces.OrderBy(_ => shuffle.Next()),
                new FactoryInPlace(
                    [.. factory.Machines.OrderBy(_ => shuffle.Next())],
                    [.. factory.Logistics.OrderBy(_ => shuffle.Next())],
                    [.. factory.Lines.OrderBy(_ => shuffle.Next())])));
        }
    }
}
