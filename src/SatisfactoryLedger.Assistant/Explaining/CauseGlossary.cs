using System.Text.RegularExpressions;

namespace SatisfactoryLedger.Assistant.Explaining;

/// <summary>
/// The trace's cause terms as the glossary's Cause entry defines them (spec #109): which terms each direction can answer
/// with, and what each means, without its **In plain words:** wordings, which are for the eval. Read from the glossary
/// embedded in this assembly, so what the model is told and the glossary can't drift apart.
/// </summary>
internal sealed partial class CauseGlossary
{
    private readonly Dictionary<string, string> _definitions;

    private CauseGlossary(IReadOnlyList<string> upstream, IReadOnlyList<string> downstream, Dictionary<string, string> definitions)
    {
        Upstream = upstream;
        Downstream = downstream;
        _definitions = definitions;
    }

    /// <summary>The glossary inside this assembly (its .csproj embeds it).</summary>
    public static CauseGlossary Embedded { get; } = FromAssembly();

    /// <summary>The causes a trace upstream can answer with, in the glossary's order.</summary>
    public IReadOnlyList<string> Upstream { get; }

    /// <summary>The causes a trace downstream can answer with, in the glossary's order.</summary>
    public IReadOnlyList<string> Downstream { get; }

    /// <summary>A term's definition, e.g. "enough is made, but other machines get part of it first."; null when it has none.</summary>
    public string? DefinitionOf(string term) => _definitions.GetValueOrDefault(term);

    /// <summary>
    /// The meaning of every cause the trace for a finding can answer with, one line each: "- taken by others: enough is
    /// made, but other machines get part of it first." A term without a definition can't be quoted, and throws.
    /// </summary>
    public string Quote(HeldBack limit) =>
        string.Join('\n', (limit == HeldBack.Starved ? Upstream : Downstream).Select(term =>
            $"- {term}: {DefinitionOf(term) ?? throw new InvalidOperationException($"The glossary doesn't define the cause '{term}'.")}"));

    public static CauseGlossary Read(string glossary)
    {
        List<string> entry = [.. glossary.Split('\n').Select(line => line.TrimEnd('\r').Trim())
            .SkipWhile(line => !line.StartsWith("**Cause**", StringComparison.Ordinal))
            .Skip(1)
            .TakeWhile(line => !Entry().IsMatch(line))];

        string why = entry.FirstOrDefault(line => line.StartsWith("Why", StringComparison.Ordinal)) ?? "";
        int down = why.IndexOf("Downstream:", StringComparison.Ordinal);
        string upPart = down < 0 ? why : why[..down];
        string downPart = down < 0 ? "" : why[down..];

        Dictionary<string, string> definitions = new(StringComparer.Ordinal);
        foreach (Match term in entry.Select(line => TermLine().Match(line)).Where(match => match.Success))
        {
            string rest = term.Groups["rest"].Value;
            int plain = rest.IndexOf("**In plain words:**", StringComparison.Ordinal);
            definitions[term.Groups["term"].Value] = (plain < 0 ? rest : rest[..plain]).Trim();
        }

        return new CauseGlossary(TermsIn(upPart), TermsIn(downPart), definitions);
    }

    private static List<string> TermsIn(string listed) => [.. Italic().Matches(listed).Select(match => match.Groups["term"].Value)];

    private static CauseGlossary FromAssembly()
    {
        using Stream stream = typeof(CauseGlossary).Assembly.GetManifestResourceStream("GLOSSARY.md")
            ?? throw new InvalidOperationException("The glossary isn't embedded in the Assistant.");
        using var reader = new StreamReader(stream);
        return Read(reader.ReadToEnd());
    }

    /// <summary>The next entry: "**Explanation**:" or "**More capacity** (of a bottleneck):" at the start of a line.</summary>
    [GeneratedRegex(@"^\*\*[^*]+\*\*( \([^)]*\))?:$")]
    private static partial Regex Entry();

    [GeneratedRegex(@"\*(?<term>[a-z][a-z' ]*)\*")]
    private static partial Regex Italic();

    [GeneratedRegex(@"^- \*(?<term>[^*]+)\*:(?<rest>.*)$")]
    private static partial Regex TermLine();
}
