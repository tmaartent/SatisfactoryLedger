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
    public static readonly IReadOnlyList<Check> All = Enum.GetValues<Check>();

    /// <summary>A check's name as a run writes it, and as reports say it: "numbers".</summary>
    public static string NameOf(Check check) => JsonNamingPolicy.CamelCase.ConvertName(check.ToString());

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
        return unsupported.Count == 0 ? new(Check.Numbers, true) : new(Check.Numbers, false, $"Numbers outside the names: {string.Join(", ", unsupported)}.");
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
        return missing.Count == 0 ? new(Check.Names, true) : new(Check.Names, false, $"Not named as the facts give them: {string.Join(", ", missing)}.");
    }

    private static CheckOutcome CauseIn(string explanation, JsonElement facts, PlainWords words)
    {
        List<string> unsaid = [.. Starts(facts).Select(start => start.GetProperty("causeTerm").GetString()!).Distinct(StringComparer.Ordinal)
            .Where(term => !words.Says(explanation, term))];
        return unsaid.Count == 0 ? new(Check.Cause, true) : new(Check.Cause, false, $"The cause isn't named: {string.Join(", ", unsaid)}.");
    }

    private static CheckOutcome PanelIn(string explanation)
    {
        if (Position().Match(explanation) is { Success: true } position)
        {
            return new(Check.Panel, false, $"Gives a position: \"{position.Value}\".");
        }

        return Lines(explanation).FirstOrDefault(line => ListItem().IsMatch(line)) is { } item
            ? new(Check.Panel, false, $"Lists: \"{item}\".")
            : new(Check.Panel, true);
    }

    private static CheckOutcome SentencesIn(string explanation, JsonElement facts)
    {
        if (Lines(explanation).FirstOrDefault(line => line.StartsWith('#') || line.Contains("**", StringComparison.Ordinal)) is { } markdown)
        {
            return new(Check.Sentences, false, $"Markdown: \"{markdown}\".");
        }

        List<string> paragraphs = [.. Paragraph().Split(explanation.Trim()).Where(paragraph => paragraph.Length > 0)];
        int starts = facts.GetProperty("starts").GetArrayLength();
        if (paragraphs.Count != starts)
        {
            return new(Check.Sentences, false, $"{paragraphs.Count} paragraphs for {starts} starts.");
        }

        List<int> counts = [.. paragraphs.Select(paragraph => SentenceEnd().Count(paragraph))];
        return counts.TrueForAll(count => count is 2 or 3)
            ? new(Check.Sentences, true)
            : new(Check.Sentences, false, $"Sentences per start: {string.Join(", ", counts)}.");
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
