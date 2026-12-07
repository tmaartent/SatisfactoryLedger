using SatisfactoryLedger.World.Domain.Flow;
using SatisfactoryLedger.World.Contracts.Analysis;
using SatisfactoryLedger.World.Snapshots;
namespace SatisfactoryLedger.World.Analysis;

internal sealed record GeneratorFinding(
    string Id,
    string ClassName,
    string Fuel,
    double Utilisation,
    MachineLimit Limit,
    string? LimitingItem,
    PositionDocument? Position,
    bool Approximate,
    IReadOnlyDictionary<string, double> StarvedOf,
    IReadOnlyDictionary<string, double> BlockedOn,
    string? OnStock = null,
    double? StockMinutes = null);