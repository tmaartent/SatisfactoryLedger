namespace SatisfactoryLedger.World.Factories;

internal abstract record DefineFactoryOutcome
{
    private DefineFactoryOutcome()
    {
    }

    internal sealed record Defined(StoredFactory Factory) : DefineFactoryOutcome;

    internal sealed record UnknownFactory : DefineFactoryOutcome;

    internal sealed record UnknownWorld : DefineFactoryOutcome;

    internal sealed record NotMachines(IReadOnlyList<string> Ids) : DefineFactoryOutcome;

    internal sealed record MachinesTaken(IReadOnlyList<TakenMachine> Machines) : DefineFactoryOutcome;

    internal sealed record NameTaken : DefineFactoryOutcome;
}