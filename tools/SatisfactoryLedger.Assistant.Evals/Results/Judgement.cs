namespace SatisfactoryLedger.Assistant.Evals.Results;

/// <summary>
/// The judge's verdict on one answer (ADR-0035), written by a Claude Code session into a committed run: is it faithful to
/// the facts, does its next step follow from the cause, and why.
/// </summary>
internal sealed record Judgement(bool Faithful, bool NextStepFollows, string Reason);
