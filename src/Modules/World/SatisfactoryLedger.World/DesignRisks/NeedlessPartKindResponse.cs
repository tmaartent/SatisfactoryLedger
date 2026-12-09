using SatisfactoryLedger.World.Domain.Pipes;

namespace SatisfactoryLedger.World.DesignRisks;

internal sealed record NeedlessPartKindResponse(NeedlessPartKind Kind, string Title, string Summary, string Pages, int Count, bool Checked, string? NotCheckedBecause);
