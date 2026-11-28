using Microsoft.Extensions.AI;

namespace SatisfactoryLedger.Assistant.Evals.Tests;

/// <summary>A chat model that always gives the same answer: the tests grade code, never a model.</summary>
internal sealed class FixedChatClient(string answer = "In the model, something holds them back. Look at it.") : IChatClient
{
    public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, answer)) { ModelId = "fixed" });

    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose()
    {
    }
}
