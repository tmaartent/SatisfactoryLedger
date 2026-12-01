namespace SatisfactoryLedger.PipeProbe;

/// <summary>How much head lift fluid buffers give in a scenario (rule 18): stock ÷ capacity × their height.</summary>
internal enum BufferFill
{
    /// <summary>None, as BR-A22 has it today.</summary>
    None,

    /// <summary>As full as the save says.</summary>
    AsSaved,

    /// <summary>Every buffer full: the most they can give.</summary>
    Full,
}
