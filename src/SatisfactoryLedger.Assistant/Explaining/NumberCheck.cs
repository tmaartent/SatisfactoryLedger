using System.Text.Json;
using System.Text.RegularExpressions;

namespace SatisfactoryLedger.Assistant.Explaining;

internal static partial class NumberCheck
{
    public static IReadOnlyList<string> Unsupported(string explanation, JsonElement facts)
    {
        List<string> names = [];
        Collect(facts, names);
        string words = names.Distinct(StringComparer.Ordinal)
            .OrderByDescending(name => name.Length)
            .Aggregate(explanation, (text, name) => text.Replace(name, " ", StringComparison.Ordinal));
        return [.. Numbers().Matches(TierMarks().Replace(words, " ")).Select(match => match.Value)];
    }

    private static void Collect(JsonElement element, List<string> names)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.String when Numbers().IsMatch(element.GetString()!):
                names.Add(element.GetString()!);
                break;
            case JsonValueKind.Object:
                foreach (JsonProperty property in element.EnumerateObject())
                {
                    Collect(property.Value, names);
                }

                break;
            case JsonValueKind.Array:
                foreach (JsonElement item in element.EnumerateArray())
                {
                    Collect(item, names);
                }

                break;
        }
    }

    [GeneratedRegex(@"\bMk\.?\s?\d+")]
    private static partial Regex TierMarks();

    [GeneratedRegex(@"\d+(?:\.\d+)?")]
    private static partial Regex Numbers();
}
