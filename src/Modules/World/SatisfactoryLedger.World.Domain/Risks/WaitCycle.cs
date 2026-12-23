namespace SatisfactoryLedger.World.Domain.Risks;

internal sealed record WaitCycle<TPlace, TWaiter>(IReadOnlyList<TPlace> Places, IReadOnlyList<IReadOnlyList<TWaiter>> Waiting);
