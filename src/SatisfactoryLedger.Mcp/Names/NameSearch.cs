using ModelContextProtocol;

using SatisfactoryLedger.Mcp.Answers;

namespace SatisfactoryLedger.Mcp.Names;

internal static class NameSearch
{
    private const int NamesSuggested = 10;

    public static Found<T> Find<T>(IReadOnlyList<T> all, Func<T, string> nameOf, string words, int limit, string what, RisksNotChecked? risksNotChecked)
    {
        IReadOnlyList<T> like = Like(all, nameOf, words);
        if (like.Count == 0)
        {
            throw NoneCalled(all.Select(nameOf), words, what, risksNotChecked?.Because);
        }

        List<T> taken = [.. like.Take(Math.Max(1, limit))];
        int leftOut = like.Count - taken.Count;
        return new Found<T>(
            like.Count,
            leftOut == 0 ? null : $"{leftOut} more {(leftOut == 1 ? "matches" : "match")}: ask for a higher limit, or for more of the name.",
            risksNotChecked,
            taken);
    }

    public static IReadOnlyList<T> Like<T>(IEnumerable<T> all, Func<T, string> nameOf, string words)
    {
        string wanted = words.Trim();
        return
        [
            .. all
                .Where(candidate => nameOf(candidate).Contains(wanted, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(candidate => string.Equals(nameOf(candidate), wanted, StringComparison.OrdinalIgnoreCase))
                .ThenBy(nameOf, StringComparer.Ordinal),
        ];
    }

    public static McpException NoneCalled(IEnumerable<string> names, string words, string what, string? risksNotCheckedBecause = null)
    {
        string wanted = words.Trim();
        List<string> all = [.. names];
        if (all.Count == 0)
        {
            return new McpException($"There's no {what} to look among. {risksNotCheckedBecause}".TrimEnd());
        }

        string[] closest =
        [
            .. all
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct()
                .OrderBy(name => Distance(name, wanted))
                .ThenBy(name => name, StringComparer.Ordinal)
                .Take(NamesSuggested),
        ];
        return new McpException(closest.Length == 0
            ? $"No {what} has a name. Ask with an empty name to get them all."
            : $"No {what} is called \"{wanted}\". The closest names: {string.Join(", ", closest)}.");
    }

    public static McpException SeveralCalled(IReadOnlyList<string> names, string words) => new(
        $"\"{words.Trim()}\" could be several: {string.Join(", ", names.Take(NamesSuggested))}{(names.Count > NamesSuggested ? ", …" : "")}. Ask again with the full name.");

    private static int Distance(string name, string wanted) =>
        name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Append(name).Min(part => EditsBetween(part.ToUpperInvariant(), wanted.ToUpperInvariant()));

    private static int EditsBetween(string from, string to)
    {
        int[] edits = [.. Enumerable.Range(0, to.Length + 1)];
        for (int row = 1; row <= from.Length; row++)
        {
            int diagonal = edits[0];
            edits[0] = row;
            for (int column = 1; column <= to.Length; column++)
            {
                int replaced = diagonal + (from[row - 1] == to[column - 1] ? 0 : 1);
                diagonal = edits[column];
                edits[column] = Math.Min(replaced, Math.Min(edits[column], edits[column - 1]) + 1);
            }
        }

        return edits[^1];
    }
}
