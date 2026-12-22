namespace SatisfactoryLedger.World.Domain.Tracing;

public enum TraceCause
{
    TooFewProducers,

    BeltFull,

    SourceAtLimit,

    TakenByOthers,

    NothingBringsIt,

    NoRecipe,

    UnknownSupply,

    ProducerOutputBlocked,

    TooFewConsumers,

    SuppliedByOthers,

    ConsumerStarved,

    StorageFull,

    NowhereToGo,

    NoDroneRefuels,

    NoVehicleRefuels,

    Unclear,
}
