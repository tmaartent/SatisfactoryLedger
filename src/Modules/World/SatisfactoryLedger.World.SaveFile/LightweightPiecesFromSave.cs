using SatisfactorySaveNet.Abstracts.Extra;
using SatisfactorySaveNet.Abstracts.Model;

using static SatisfactoryLedger.World.SaveFile.SavedProperties;

namespace SatisfactoryLedger.World.SaveFile;

internal static class LightweightPiecesFromSave
{
    public static IReadOnlyList<SavedLightweightPiece> Of(Dictionary<string, ComponentObject> byPath) =>
    [
        .. byPath.Values.OfType<ActorObject>()
            .Select(actor => actor.ExtraData).OfType<LightweightBuildableSubsystem>()
            .SelectMany(subsystem => subsystem.Objects)
            .SelectMany(PiecesOf),
    ];

    private static IEnumerable<SavedLightweightPiece> PiecesOf(ExtraObject ofOneClass)
    {
        string className = ShortName(ofOneClass.ClassName);
        return ofOneClass.Instances.Where(piece => !IsRemoved(piece)).Select(piece => new SavedLightweightPiece(
            className,
            new SavedPosition(piece.Translation.X, piece.Translation.Y, piece.Translation.Z),
            new SavedRotation(piece.Rotation.X, piece.Rotation.Y, piece.Rotation.Z, piece.Rotation.W)));
    }

    private static bool IsRemoved(ExtraInstance piece) => string.IsNullOrEmpty(piece.BuildWithRecipe.PathName);
}
