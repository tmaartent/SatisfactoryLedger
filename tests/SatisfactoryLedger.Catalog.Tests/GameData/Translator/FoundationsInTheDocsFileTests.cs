using System.Text.RegularExpressions;

using SatisfactoryLedger.Catalog.Domain.GameObjects;
using SatisfactoryLedger.Catalog.GameData.DocsFile.Dto;
using SatisfactoryLedger.Catalog.GameData.Translator;

namespace SatisfactoryLedger.Catalog.Tests.GameData.Translator;

public partial class FoundationsInTheDocsFileTests
{
    private static readonly Dictionary<string, FoundationShape> ShapeByDisplayName = new(StringComparer.Ordinal)
    {
        ["Foundation"] = FoundationShape.Flat,
        ["Half Foundation"] = FoundationShape.Flat,
        ["Frame Floor"] = FoundationShape.Flat,
        ["Frame Foundation"] = FoundationShape.Flat,
        ["Glass Frame Foundation"] = FoundationShape.Flat,
        ["Ramp"] = FoundationShape.Ramp,
        ["Frame Ramp"] = FoundationShape.Ramp,
        ["Double Ramp"] = FoundationShape.DoubleRamp,
        ["Inverted Ramp"] = FoundationShape.InvertedRamp,
        ["Inverted Frame Ramp"] = FoundationShape.InvertedRamp,
        ["Up Corner Ramp"] = FoundationShape.UpCornerRamp,
        ["Down Corner Ramp"] = FoundationShape.DownCornerRamp,
        ["Inverted Up Corner"] = FoundationShape.InvertedUpCornerRamp,
        ["Inverted Down Corner"] = FoundationShape.InvertedDownCornerRamp,
        ["Foundation Stairs"] = FoundationShape.Stairs,
        ["Inner Corner Extension"] = FoundationShape.InnerCornerExtension,
        ["Outer Corner Extension"] = FoundationShape.OuterCornerExtension,
        ["Quarter Pipe"] = FoundationShape.QuarterPipe,
        ["Inner Corner Quarter Pipe"] = FoundationShape.InnerCornerQuarterPipe,
        ["Outer Corner Quarter Pipe"] = FoundationShape.OuterCornerQuarterPipe,
        ["Inverted Quarter Pipe"] = FoundationShape.InvertedQuarterPipe,
        ["Inverted Inner Corner Quarter Pipe"] = FoundationShape.InvertedInnerCornerQuarterPipe,
        ["Inverted Outer Corner Quarter Pipe"] = FoundationShape.InvertedOuterCornerQuarterPipe,
    };

    private static Task<List<GameDataGroupDto>> DocsFileAsync() => DocsFixture.Import("Fixtures/en-US.json");

    private static async Task<Foundation> FoundationAsync(string id) =>
        Assert.Single(SatisfactoryTranslator.TranslateToFoundations(await DocsFileAsync()), foundation => foundation.Id.Id == id);

    [Fact]
    public async Task Every_foundation_has_the_shape_its_display_name_says()
    {
        List<GameDataGroupDto> docsFile = await DocsFileAsync();
        Dictionary<string, string> displayNames = SatisfactoryTranslator.TranslateToBuildables(docsFile).ToDictionary(named => named.Id.Id, named => named.Name);

        List<Foundation> foundations = SatisfactoryTranslator.TranslateToFoundations(docsFile);

        Assert.Equal(215, foundations.Count);
        Assert.All(foundations, foundation =>
            Assert.Equal((foundation.Id.Id, ShapeByDisplayName[HeightInTheName().Replace(displayNames[foundation.Id.Id], "")]), (foundation.Id.Id, foundation.Shape)));
    }

    [Theory]
    [InlineData("Build_Foundation_8x4_01_C", 800, 800, 400)]
    [InlineData("Build_Foundation_8x1_01_C", 800, 800, 100)]
    [InlineData("Build_Flat_Frame_01_C", 800, 800, 40)]
    [InlineData("Build_QuarterPipeMiddle_Concrete_8x2_C", 400, 800, 200)]
    [InlineData("Build_QuarterPipeMiddleOutCorner_Ficsit_4x1_C", 400, 400, 100)]
    public async Task A_foundation_has_the_size_of_its_box(string id, int sizeX, int sizeY, int height)
    {
        Foundation foundation = await FoundationAsync(id);

        Assert.Equal((sizeX, sizeY, height), (foundation.SizeX, foundation.SizeY, foundation.Height));
    }

    [Theory]
    [InlineData("Build_Ramp_8x4_01_C", 400)]
    [InlineData("Build_RampDouble_C", 400)]
    [InlineData("Build_RampDouble_Concrete_8x1_C", 200)]
    [InlineData("Build_Ramp_8x8x8_C", 800)]
    [InlineData("Build_Ramp_UpCorner_Concrete_8x2_C", 200)]
    public async Task A_ramp_rises_over_its_full_height_a_double_one_too(string id, int rise)
    {
        Foundation ramp = await FoundationAsync(id);

        Assert.Equal((rise, rise), (ramp.Rise, ramp.Height));
    }

    [Fact]
    public async Task A_half_foundation_is_flat_though_its_class_name_says_quarter_pipe()
    {
        Assert.Equal(FoundationShape.Flat, (await FoundationAsync("Build_QuarterPipeMiddle_Asphalt_8x4_C")).Shape);
    }

    [Fact]
    public async Task A_roof_is_no_foundation()
    {
        Assert.DoesNotContain(
            SatisfactoryTranslator.TranslateToFoundations(await DocsFileAsync()),
            foundation => foundation.Id.Id.StartsWith("Build_Roof_", StringComparison.Ordinal));
    }

    [GeneratedRegex(@"\s\(\d\sm\)$")]
    private static partial Regex HeightInTheName();
}
