using System.Text.Json;

namespace SatisfactoryLedger.Assistant.Evals.Results;

/// <summary>A case in a run: what it is about, the facts the answers stand on (the trace tool's answer), and each answer.</summary>
internal sealed record CaseResult(string Name, string Story, JsonElement Facts, IReadOnlyList<AnswerResult> Answers);
