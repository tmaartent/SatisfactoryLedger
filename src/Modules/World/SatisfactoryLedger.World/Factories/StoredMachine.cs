using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Factories;

internal sealed record StoredMachine(string Id, string ClassName, double? X, double? Y, double? Z)
{
    public static StoredMachine From(BuildableDocument machine) =>
        new(machine.Id, machine.ClassName, machine.Position?.X, machine.Position?.Y, machine.Position?.Z);
}
