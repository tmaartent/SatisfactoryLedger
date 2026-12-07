using SatisfactoryLedger.SharedKernel;
using SatisfactoryLedger.World.Domain;

namespace SatisfactoryLedger.World.SaveFile;

public sealed record SavedMachine(BuildableId Id, string ClassName, string? Recipe, ClockSpeed ClockSpeed, decimal ProductionBoost)
    : SavedBuildable(Id, ClassName)
{
    public IReadOnlyDictionary<string, decimal>? InputContents { get; init; }

    public IReadOnlyDictionary<string, decimal>? OutputContents { get; init; }
}