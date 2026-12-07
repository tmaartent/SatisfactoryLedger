using System.Text.RegularExpressions;

namespace SatisfactoryLedger.Assistant.Evals.Checks;

internal sealed partial class PlainWords
{
    private readonly Dictionary<string, IReadOnlyList<string>> _wordings;

    private PlainWords(IReadOnlyList<string> listed, Dictionary<string, IReadOnlyList<string>> wordings)
    {
        Listed = listed;
        _wordings = wordings;
    }

    public IReadOnlyList<string> Listed { get; }

    public IReadOnlyList<string> Terms => [.. _wordings.Keys];

    public static PlainWords FromGlossary() => Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "GLOSSARY.md")));

    public static PlainWords Read(string glossary)
    {
        List<string> entry = [.. glossary.Split('\n').Select(line => line.TrimEnd('\r').Trim())
            .SkipWhile(line => !line.StartsWith("**Cause**", StringComparison.Ordinal))
            .Skip(1)
            .TakeWhile(line => !NextGlossaryEntry().IsMatch(line))];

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

    public IReadOnlyList<string> For(string term) => _wordings.GetValueOrDefault(term) ?? [];

    public bool Says(string text, string term) => For(term).Any(words => Pattern(words).IsMatch(text));

    private static Regex Pattern(string words) =>
        new(string.Join(@"[^.!?]*?", words.Split('…', StringSplitOptions.TrimEntries).Select(Regex.Escape)), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    [GeneratedRegex(@"^\*\*[^*]+\*\*( \([^)]*\))?:$")]
    private static partial Regex NextGlossaryEntry();

    [GeneratedRegex(@"\*(?<term>[a-z][a-z' ]*)\*")]
    private static partial Regex Italic();

    [GeneratedRegex(@"^- \*(?<term>[^*]+)\*:(?<rest>.*)$")]
    private static partial Regex TermLine();

    [GeneratedRegex("\"(?<words>[^\"]+)\"")]
    private static partial Regex Quoted();
}
