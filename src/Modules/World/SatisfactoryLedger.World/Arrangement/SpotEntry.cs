using SatisfactoryLedger.World.Domain.Arrangement;

namespace SatisfactoryLedger.World.Arrangement;

internal sealed record SpotEntry(GridRectangle Squares, IReadOnlyList<WorldPoint> Way);
