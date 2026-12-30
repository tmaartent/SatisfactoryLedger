using SatisfactoryLedger.Catalog.Domain.GameObjects;
using SatisfactoryLedger.Catalog.GameData.DocsFile.Dto;

namespace SatisfactoryLedger.Catalog.GameData.Translator;

internal static class FoundationShapes
{
    private static readonly (string Start, string End, FoundationShape Shape)[] ShapeByName =
    [
        ("Build_Ramp_UpCorner_", "", FoundationShape.UpCornerRamp),
        ("Build_Ramp_Diagonal_", "_02_C", FoundationShape.UpCornerRamp),
        ("Build_Ramp_DownCorner_", "", FoundationShape.DownCornerRamp),
        ("Build_Ramp_Diagonal_", "_01_C", FoundationShape.DownCornerRamp),
        ("Build_InvertedRamp_UCorner_", "", FoundationShape.InvertedUpCornerRamp),
        ("Build_RampInverted_", "_Corner_01_C", FoundationShape.InvertedUpCornerRamp),
        ("Build_InvertedRamp_DCorner_", "", FoundationShape.InvertedDownCornerRamp),
        ("Build_RampInverted_", "_Corner_02_C", FoundationShape.InvertedDownCornerRamp),
        ("Build_QuarterPipeMiddleInCorner_", "", FoundationShape.InnerCornerExtension),
        ("Build_QuarterPipeMiddleOutCorner_", "", FoundationShape.OuterCornerExtension),
        ("Build_QuarterPipeMiddle_", "", FoundationShape.Flat),
        ("Build_QuarterPipeInCorner_", "", FoundationShape.InnerCornerQuarterPipe),
        ("Build_QuarterPipeCorner_01_C", "", FoundationShape.InnerCornerQuarterPipe),
        ("Build_QuarterPipeOutCorner_", "", FoundationShape.OuterCornerQuarterPipe),
        ("Build_QuarterPipeCorner_03_C", "", FoundationShape.OuterCornerQuarterPipe),
        ("Build_DownQuarterPipeInCorner_", "", FoundationShape.InvertedInnerCornerQuarterPipe),
        ("Build_QuarterPipeCorner_02_C", "", FoundationShape.InvertedInnerCornerQuarterPipe),
        ("Build_DownQuarterPipeOutCorner_", "", FoundationShape.InvertedOuterCornerQuarterPipe),
        ("Build_QuarterPipeCorner_04_C", "", FoundationShape.InvertedOuterCornerQuarterPipe),
        ("Build_DownQuarterPipe_", "", FoundationShape.InvertedQuarterPipe),
        ("Build_QuarterPipe_02_C", "", FoundationShape.InvertedQuarterPipe),
        ("Build_QuarterPipe_", "", FoundationShape.QuarterPipe),
    ];

    public static FoundationShape Of(FoundationDto foundation) => ShapeByName
        .Where(name => foundation.ClassName.StartsWith(name.Start, StringComparison.Ordinal) && foundation.ClassName.EndsWith(name.End, StringComparison.Ordinal))
        .Select(name => name.Shape)
        .FirstOrDefault(FoundationShape.Flat);

    public static FoundationShape Of(RampDto ramp) => ramp switch
    {
        { IsDoubleRamp: "True" } => FoundationShape.DoubleRamp,
        { IsInverted: "True" } => FoundationShape.InvertedRamp,
        _ when ramp.ClassName.StartsWith("Build_Stair_", StringComparison.Ordinal) => FoundationShape.Stairs,
        _ => FoundationShape.Ramp,
    };
}
