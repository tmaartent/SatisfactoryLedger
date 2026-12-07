namespace SatisfactoryLedger.Assistant.Models;

internal sealed class ChatModels(IReadOnlyList<string> keys)
{
    public const string Local = "local";

    public const string Claude = "claude";

    public IReadOnlyList<string> Keys { get; } = keys;

    public string Default => Keys[0];
}
