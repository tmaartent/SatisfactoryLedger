namespace SatisfactoryLedger.Assistant.Evals.Results;

internal sealed record Judgement(bool Faithful, bool NextStepFollows, string Reason);
