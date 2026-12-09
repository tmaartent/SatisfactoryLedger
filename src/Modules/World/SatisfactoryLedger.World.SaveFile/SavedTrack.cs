using SatisfactoryLedger.World.Domain;

namespace SatisfactoryLedger.World.SaveFile;

public sealed record SavedTrack(BuildableId Id, IReadOnlyList<SavedCurvePoint> Curve);
