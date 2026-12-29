using SatisfactorySaveNet.Abstracts.Extra;
using SatisfactorySaveNet.Abstracts.Maths.Vector;
using SatisfactorySaveNet.Abstracts.Model;

using static SatisfactoryLedger.World.SaveFile.Tests.HandBuiltSave;
using static SatisfactoryLedger.World.SaveFile.Tests.TestWorldSave;

namespace SatisfactoryLedger.World.SaveFile.Tests;

public class LightweightPiecesTests
{
    private const string Foundation = "Build_Foundation_8x4_01_C";
    private const string LowFoundation = "Build_Foundation_8x1_01_C";
    private const string Recipe = "/Game/FactoryGame/Recipes/Buildings/Foundations/Recipe_Foundation_8x4_01.Recipe_Foundation_8x4_01_C";

    [Fact]
    public void The_test_world_has_its_foundations()
    {
        Assert.Equal([(Foundation, 239)], CountsOf(Save));
    }

    [Fact]
    public void The_world_with_generators_has_its_foundations()
    {
        Assert.Equal([(Foundation, 340)], CountsOf(GeneratorsSave));
    }

    [Fact]
    public void The_truck_test_world_has_its_foundations_and_ramps()
    {
        Assert.Equal(
            [(LowFoundation, 2), (Foundation, 3204), ("Build_Ramp_8x2_01_C", 12), ("Build_Ramp_8x4_01_C", 2)],
            CountsOf(TruckTestWorldSave));
    }

    [Fact]
    public void The_rail_test_world_has_its_foundations()
    {
        Assert.Equal([(Foundation, 8580)], CountsOf(RailTestWorldSave));
    }

    [Fact]
    public void A_piece_the_player_removed_is_left_out()
    {
        Assert.Equal([(LowFoundation, 224), (Foundation, 2731)], CountsOf(PipeTestWorldSave));
    }

    [Fact]
    public void A_piece_has_its_place_and_its_rotation()
    {
        SavedLightweightPiece first = Save.LightweightPieces[0];

        Assert.Equal(new SavedPosition(256_000, -198_400, 3_500), first.Position);
        Assert.Equal((0, 0, 0.7071, 0.7071), (first.Rotation.X, first.Rotation.Y, Math.Round(first.Rotation.Z, 4), Math.Round(first.Rotation.W, 4)));
    }

    [Fact]
    public void A_tilted_piece_keeps_its_whole_rotation()
    {
        SavedLightweightPiece tilted = Assert.Single(LightweightPiecesFromSave.Of(SavedObjects([Subsystem(Piece(new Vector4D(0.1, -0.2, 0.3, 0.9273618495495704)))])));

        Assert.Equal((Foundation, new SavedRotation(0.1, -0.2, 0.3, 0.9273618495495704)), (tilted.ClassName, tilted.Rotation));
    }

    [Fact]
    public void A_save_without_such_pieces_has_none()
    {
        Assert.Empty(LightweightPiecesFromSave.Of([]));
    }

    private static IEnumerable<(string ClassName, int Pieces)> CountsOf(SavedWorld world) =>
        world.LightweightPieces.CountBy(piece => piece.ClassName).Select(count => (count.Key, count.Value)).OrderBy(count => count.Key, StringComparer.Ordinal);

    private static ActorObject Subsystem(params ExtraInstance[] pieces) => new()
    {
        TypePath = "/Script/FactoryGame.FGLightweightBuildableSubsystem",
        ObjectReference = Reference(LevelPath + "LightweightBuildableSubsystem"),
        Components = [],
        Properties = [],
        ExtraData = new LightweightBuildableSubsystem
        {
            Objects = [new ExtraObject { ClassName = $"/Game/FactoryGame/Buildable/Building/Foundation/Build_Foundation_8x4_01.{Foundation}", Instances = pieces }],
        },
    };

    private static ExtraInstance Piece(Vector4D rotation) => new()
    {
        PathName = LevelPath + "LightweightBuildable_1",
        Rotation = rotation,
        SwatchDescription = Reference(""),
        MaterialDescription = Reference(""),
        PatternDescription = Reference(""),
        SkinDescription = Reference(""),
        PaintFinish = Reference(""),
        BuildWithRecipe = Reference(Recipe),
        BlueprintProxy = Reference(""),
    };
}
