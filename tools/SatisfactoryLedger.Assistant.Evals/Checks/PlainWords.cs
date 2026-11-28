using System.Text.RegularExpressions;

namespace SatisfactoryLedger.Assistant.Evals.Checks;

/// <summary>
/// How an explanation may say each cause (ADR-0035): the cause term itself, or a wording of its **In plain words:** line
/// in the glossary's Cause entry. The glossary is the one source: a fair wording the eval doesn't accept is added there.
/// </summary>
internal sealed partial class PlainWords
{
    private readonly Dictionary<string, IReadOnlyList<string>> _wordings;

    private PlainWords(IReadOnlyList<string> listed, Dictionary<string, IReadOnlyList<string>> wordings)
    {
        Listed = listed;
        _wordings = wordings;
    }

    /// <summary>The cause terms the Cause entry lists, upstream and downstream, each once.</summary>
    public IReadOnlyList<string> Listed { get; }

    /// <summary>The cause terms with a line of their own, in the glossary's order.</summary>
    public IReadOnlyList<string> Terms => [.. _wordings.Keys];

    /// <summary>The glossary copied beside the tool (its .csproj links it).</summary>
    public static PlainWords FromGlossary() => Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "GLOSSARY.md")));

    public static PlainWords Read(string glossary)
    {
        List<string> entry = [.. glossary.Split('\n').Select(line => line.TrimEnd('\r').Trim())
            .SkipWhile(line => !line.StartsWith("**Cause**", StringComparison.Ordinal))
            .Skip(1)
            .TakeWhile(line => !Entry().IsMatch(line))];

        List<string> listed = [.. entry.Where(line => line.StartsWith("Why", StringComparison.Ordinal))
            .SelectMany(line => Italic().Matches(line).Select(match => match.Groups["term"].Value))
            .Distinct(StringComparer.Ordinal)];

        Dictionary<string, IReadOnlyList<string>> wordings = new(StringComparer.Ordinal);
        foreach (Match term in entry.Select(line => TermLine().Match(line)).Where(match => match.Success))
        {
            string words = term.Groups["rest"].Value;
            int plain = words.IndexOf("**In plain words:**", StringComparison.Ordinal);
            IEnumerable<string> said = plain < 0 ? [] : Quoted().Matches(words[plain..]).Select(match => match.Groups["words"].Value);
            wordings[term.Groups["term"].Value] = [term.Groups["term"].Value, .. said];
        }

        return new PlainWords(listed, wordings);
    }

    /// <summary>The term and its wordings; nothing for a term the glossary doesn't have.</summary>
    public IReadOnlyList<string> For(string term) => _wordings.GetValueOrDefault(term) ?? [];

    /// <summary>
    /// Whether a text says the cause, by its term or a wording of it, in any case. A wording's "…" stands for any words
    /// within the same sentence: "too few … producing" is said by "too few Smelter machines producing".
    /// </summary>
    public bool Says(string text, string term) => For(term).Any(words => Pattern(words).IsMatch(text));

    private static Regex Pattern(string words) =>
        new(string.Join(@"[^.!?]*?", words.Split('…', StringSplitOptions.TrimEntries).Select(Regex.Escape)), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>The next entry: "**Explanation**:" or "**More capacity** (of a bottleneck):" at the start of a line.</summary>
    [GeneratedRegex(@"^\*\*[^*]+\*\*( \([^)]*\))?:$")]
    private static partial Regex Entry();

    [GeneratedRegex(@"\*(?<term>[a-z][a-z' ]*)\*")]
    private static partial Regex Italic();

    [GeneratedRegex(@"^- \*(?<term>[^*]+)\*:(?<rest>.*)$")]
    private static partial Regex TermLine();

    [GeneratedRegex("\"(?<words>[^\"]+)\"")]
    private static partial Regex Quoted();
}
