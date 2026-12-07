namespace SatisfactoryLedger.PipeProbe;

/// <summary>One place a rule hits: the piece to look at in the game, and what is there.</summary>
internal sealed record Hit(string Piece, string What);
