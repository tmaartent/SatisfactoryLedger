using System.Diagnostics;

using Microsoft.Extensions.AI;

namespace SatisfactoryLedger.Assistant.Evals.Running;

/// <summary>A chat model that times each of its calls, so a run records the latency per call (one call per start).</summary>
internal sealed class TimedChatClient(IChatClient model) : DelegatingChatClient(model)
{
    private readonly List<long> _calls = [];

    /// <summary>Each call's time in milliseconds since the last <see cref="Take"/>.</summary>
    public IReadOnlyList<long> Take()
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
