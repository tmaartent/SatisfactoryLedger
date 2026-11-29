using Microsoft.Extensions.AI;

namespace SatisfactoryLedger.Assistant.Evals.Cases;

/// <summary>
/// A chat model that keeps the prompts it's sent and answers each with the same sentence: what a model would read for a
/// case, without asking one.
/// </summary>
internal sealed class PromptRecorder : IChatClient
{
    private readonly List<IReadOnlyList<ChatMessage>> _prompts = [];

    public IReadOnlyList<IReadOnlyList<ChatMessage>> Prompts => _prompts;

    public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        _prompts.Add([.. messages]);
        return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, "In the model, something holds them back. Look at it.")));
    }

    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose()
    {
    }
}
