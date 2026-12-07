using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Factories;

internal static class ClaimedMachines
{
    public static IReadOnlyList<TakenMachine> Among(IEnumerable<string> chosen, Guid claimant, SnapshotDocument snapshot, IEnumerable<StoredFactory> factories)
    {
        var inSnapshot = SnapshotFactories.Of(snapshot, factories);
        List<TakenMachine> taken = [];
        foreach (string id in chosen)
        {
            if (inSnapshot.Owners.TryGetValue(BuildableId.Of(id), out Guid owner) && owner != claimant)
            {
                taken.Add(new TakenMachine(id, inSnapshot.Find(owner)!.Factory.Name));
            }
        }

        return taken;
    }
}
