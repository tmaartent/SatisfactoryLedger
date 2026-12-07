using SatisfactoryLedger.SharedKernel;
using SatisfactoryLedger.World.Domain;

namespace SatisfactoryLedger.World.SaveFile;

public sealed record SavedConsumer(BuildableId Id, string ClassName) : SavedBuildable(Id, ClassName)
{
    public string? Fuel { get; init; }

    public ClockSpeed? ClockSpeed { get; init; }

    public bool TakesLeftoversOnly { get; init; }

    public IReadOnlyDictionary<string, decimal>? FuelContents { get; init; }
}