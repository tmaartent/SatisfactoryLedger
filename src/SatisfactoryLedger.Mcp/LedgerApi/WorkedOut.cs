namespace SatisfactoryLedger.Mcp.LedgerApi;

internal abstract record WorkedOut<T>
{
    private WorkedOut()
    {
    }

    public WorkedOut<TNext> Map<TNext>(Func<T, TNext> map) => this switch
    {
        Ready ready => new WorkedOut<TNext>.Ready(map(ready.Answer)),
        Failed failed => new WorkedOut<TNext>.Failed(failed.Reason),
        _ => new WorkedOut<TNext>.Pending(),
    };

    public sealed record Ready(T Answer) : WorkedOut<T>;

    public sealed record Pending : WorkedOut<T>;

    public sealed record Failed(string Reason) : WorkedOut<T>;
}
