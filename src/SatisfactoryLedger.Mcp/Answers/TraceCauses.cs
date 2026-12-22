namespace SatisfactoryLedger.Mcp.Answers;

internal static class TraceCauses
{
    public const string TooFewProducers = "too few producers";
    public const string Bottleneck = "bottleneck";
    public const string SourceAtLimit = "source at its limit";
    public const string TakenByOthers = "taken by others";
    public const string NothingBringsIt = "nothing brings it";
    public const string WithoutARecipe = "without a recipe";
    public const string UnknownSupply = "unknown supply";
    public const string ProducerOutputBlocked = "producer output blocked";
    public const string TooFewConsumers = "too few consumers";
    public const string SuppliedByOthers = "supplied by others";
    public const string ConsumerStarved = "consumer starved";
    public const string StorageFull = "storage full";
    public const string NowhereToGo = "nowhere to go";
    public const string NoDroneRefuelsHere = "no drone refuels here";
    public const string NoVehicleRefuelsHere = "no vehicle refuels here";
    public const string Unclear = "unclear";

    private static readonly Dictionary<string, string> Terms = new(StringComparer.Ordinal)
    {
        ["tooFewProducers"] = TooFewProducers,
        ["beltFull"] = Bottleneck,
        ["sourceAtLimit"] = SourceAtLimit,
        ["takenByOthers"] = TakenByOthers,
        ["nothingBringsIt"] = NothingBringsIt,
        ["noRecipe"] = WithoutARecipe,
        ["unknownSupply"] = UnknownSupply,
        ["producerOutputBlocked"] = ProducerOutputBlocked,
        ["tooFewConsumers"] = TooFewConsumers,
        ["suppliedByOthers"] = SuppliedByOthers,
        ["consumerStarved"] = ConsumerStarved,
        ["storageFull"] = StorageFull,
        ["nowhereToGo"] = NowhereToGo,
        ["noDroneRefuels"] = NoDroneRefuelsHere,
        ["noVehicleRefuels"] = NoVehicleRefuelsHere,
        ["unclear"] = Unclear,
    };

    public static string TermOf(string cause) => Terms.GetValueOrDefault(cause, cause);
}
