using System.Text.RegularExpressions;

namespace SatisfactoryLedger.ArchitectureTests;

public static partial class RuleCoverage
{
    public static IReadOnlyList<string> Uncovered(string businessRules, IEnumerable<TestSource> tests)
    {
        HashSet<string> carried = [.. tests.SelectMany(CarriedRules)];

        return
        [
            .. RuleRow().Matches(businessRules)
                .Where(row => !row.Groups["superseded"].Success)
                .Select(row => row.Groups["id"].Value)
                .Where(id => !carried.Contains(id)),
        ];
    }

    private static IEnumerable<string> CarriedRules(TestSource test) =>
        test.Path.EndsWith(".ts", StringComparison.Ordinal)
            ? DescribeTitle().Matches(test.Text).SelectMany(title => RuleId().Matches(title.Groups["title"].Value)).Select(id => id.Value)
            : RuleTrait().Matches(test.Text).Select(trait => trait.Groups["id"].Value);

    [GeneratedRegex(@"^\|\s*\*\*(?<id>BR-[A-Z]+\d+)\*\*\s*\|\s*(?<superseded>\*Superseded\b)?", RegexOptions.Multiline)]
    private static partial Regex RuleRow();

    [GeneratedRegex(@"\[\s*Trait\s*\(\s*""Rule""\s*,\s*""(?<id>BR-[A-Z]+\d+)""\s*\)\s*\]")]
    private static partial Regex RuleTrait();

    [GeneratedRegex(@"\bdescribe\s*\(\s*(?<quote>['""`])(?<title>.*?)\k<quote>")]
    private static partial Regex DescribeTitle();

    [GeneratedRegex(@"\bBR-[A-Z]+\d+\b")]
    private static partial Regex RuleId();
}
