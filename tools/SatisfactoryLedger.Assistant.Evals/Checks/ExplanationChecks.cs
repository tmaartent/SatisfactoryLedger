using System.Text.Json;
using System.Text.RegularExpressions;

using SatisfactoryLedger.Assistant.Explaining;

namespace SatisfactoryLedger.Assistant.Evals.Checks;

/// <summary>
/// The checks code grades an explanation by (ADR-0035), each pass or fail, from the explanation, the facts it stands on
/// (the trace tool's answer) and the glossary's wordings. Each holds a rule of the prompt (ADR-0030) that code can decide;
/// whether the answer is faithful and its next step follows is the judge's.
/// </summary>
internal static partial class ExplanationChecks
{
    /// <summary>No number outside the names the facts give (step 64).</summary>
    public const string Numbers = "numbers";

    /// <summary>Each start's item, and the building where it starts, as the facts give them.</summary>
    public const string Names = "names";

    /// <summary>Each start's cause, by its glossary term or its In plain words.</summary>
    public const string Cause = "cause";

    /// <summary>No positions and no list: the panel beside the text gives where each start is.</summary>
    public const string Panel = "panel";

    /// <summary>Each start in a paragraph of its own, of two or three sentences of plain text.</summary>
    public const string Sentences = "sentences";

    /// <summary>Every check, in the order they're reported.</summary>
    public static readonly IReadOnlyList<string> All = [Numbers, Names, Cause, Panel, Sentences];

    public static IReadOnlyList<CheckOutcome> Grade(string explanation, JsonElement facts, PlainWords words) =>
    [
        NumbersIn(explanation, facts),
        NamesIn(explanation, facts),
        CauseIn(explanation, facts, words),
        PanelIn(explanation),
        SentencesIn(explanation, facts),
    ];

    private static CheckOutcome NumbersIn(string explanation, JsonElement facts)
    {
        IReadOnlyList<string> unsupported = NumberCheck.Unsupported(explanation, facts);
        return unsupported.Count == 0 ? new(Numbers, true) : new(Numbers, false, $"Numbers outside the names: {string.Join(", ", unsupported)}.");
    }

    private static CheckOutcome NamesIn(string explanation, JsonElement facts)
    {
        List<string> missing =
        [
            .. Starts(facts)
                .SelectMany(start => new[]
                {
                    start.GetProperty("item").GetString(),
                    start.GetProperty("at").EnumerateArray().Select(at => at.GetProperty("building").GetString()).FirstOrDefault(),
                })
                .OfType<string>()
                .Distinct(StringComparer.Ordinal)
                .Where(name => !explanation.Contains(name, StringComparison.Ordinal)),
        ];
        return missing.Count == 0 ? new(Names, true) : new(Names, false, $"Not named as the facts give them: {string.Join(", ", missing)}.");
    }

    private static CheckOutcome CauseIn(string explanation, JsonElement facts, PlainWords words)
    {
        List<string> unsaid = [.. Starts(facts).Select(start => start.GetProperty("causeTerm").GetString()!).Distinct(StringComparer.Ordinal)
            .Where(term => !words.Says(explanation, term))];
        return unsaid.Count == 0 ? new(Cause, true) : new(Cause, false, $"The cause isn't named: {string.Join(", ", unsaid)}.");
    }

    private static CheckOutcome PanelIn(string explanation)
    {
        if (Position().Match(explanation) is { Success: true } position)
        {
            return new(Panel, false, $"Gives a position: \"{position.Value}\".");
        }

        return Lines(explanation).FirstOrDefault(line => ListItem().IsMatch(line)) is { } item
            ? new(Panel, false, $"Lists: \"{item}\".")
            : new(Panel, true);
    }

    private static CheckOutcome SentencesIn(string explanation, JsonElement facts)
    {
        if (Lines(explanation).FirstOrDefault(line => line.StartsWith('#') || line.Contains("**", StringComparison.Ordinal)) is { } markdown)
        {
            return new(Sentences, false, $"Markdown: \"{markdown}\".");
        }

        List<string> paragraphs = [.. Paragraph().Split(explanation.Trim()).Where(paragraph => paragraph.Length > 0)];
        int starts = facts.GetProperty("starts").GetArrayLength();
        if (paragraphs.Count != starts)
        {
            return new(Sentences, false, $"{paragraphs.Count} paragraphs for {starts} starts.");
        }

        List<int> counts = [.. paragraphs.Select(paragraph => SentenceEnd().Count(paragraph))];
        return counts.TrueForAll(count => count is 2 or 3)
            ? new(Sentences, true)
            : new(Sentences, false, $"Sentences per start: {string.Join(", ", counts)}.");
    }

    private static JsonElement.ArrayEnumerator Starts(JsonElement facts) => facts.GetProperty("starts").EnumerateArray();

    private static IEnumerable<string> Lines(string text) => text.Split('\n').Select(line => line.Trim());

    /// <summary>Where something stands, in words: the panel links each place to the map instead.</summary>
    [GeneratedRegex(@"\b(positions?|coordinates?|metres?|meters?)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Position();

    /// <summary>A bullet or a numbered item at the start of a line.</summary>
    [GeneratedRegex(@"^([-*•]|\d+[.)])\s")]
    private static partial Regex ListItem();

    [GeneratedRegex(@"\n\s*\n")]
    private static partial Regex Paragraph();

    /// <summary>A full stop, question or exclamation mark before a space or the end: the point of "Mk.1" isn't one.</summary>
    [GeneratedRegex(@"[.!?]+(?=\s|$)")]
    private static partial Regex SentenceEnd();
}
