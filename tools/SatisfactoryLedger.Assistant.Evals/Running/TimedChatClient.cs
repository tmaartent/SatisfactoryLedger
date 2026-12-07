using System.Diagnostics;

using Microsoft.Extensions.AI;

namespace SatisfactoryLedger.Assistant.Evals.Running;

internal sealed class TimedChatClient(IChatClient model) : DelegatingChatClient(model)
{
    private readonly List<long> _calls = [];

    public IReadOnlyList<long> TakeLatencies()
    {
        List<long> calls = [.. _calls];
        _calls.Clear();
        return calls;
    }

    public override async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        long started = Stopwatch.GetTimestamp();
        ChatResponse response = await base.GetResponseAsync(messages, options, cancellationToken);
        _calls.Add((long)Stopwatch.GetElapsedTime(started).TotalMilliseconds);
        return response;
    }
}
