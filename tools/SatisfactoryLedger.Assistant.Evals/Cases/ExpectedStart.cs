namespace SatisfactoryLedger.Assistant.Evals.Cases;

/// <summary>A start a case's trace gives: its cause by the glossary's term, and its item by its in-game name.</summary>
internal sealed record ExpectedStart(string CauseTerm, string Item);
