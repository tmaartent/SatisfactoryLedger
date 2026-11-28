namespace SatisfactoryLedger.Assistant.Evals.Checks;

/// <summary>The checks code grades an explanation by (ADR-0035), in the order they're reported; written camelCase in a run.</summary>
internal enum Check
{
    /// <summary>No number outside the names the facts give (step 64).</summary>
    Numbers,

    /// <summary>Each start's item, and the building where it starts, as the facts give them.</summary>
    Names,

    /// <summary>Each start's cause, by its glossary term or its In plain words.</summary>
    Cause,

    /// <summary>No positions and no list: the panel beside the text gives where each start is.</summary>
    Panel,

    /// <summary>Each start in a paragraph of its own, of two or three sentences of plain text.</summary>
    Sentences,
}
