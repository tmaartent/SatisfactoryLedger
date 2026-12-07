using System.Text.RegularExpressions;

namespace SatisfactoryLedger.ArchitectureTests;

public partial class RuleCoverageOverTheTreeTests
{
    private const string BusinessRulesPath = "docs/domain/business-rules.md";
    private const string UntestedRulesPath = "tests/SatisfactoryLedger.ArchitectureTests/untested-rules.txt";
    private static readonly string[] WebTestFolders = ["web/src", "web/e2e"];

    [Fact]
    public void Every_live_business_rule_is_carried_by_a_test_or_listed_as_untested()
    {
        IReadOnlyList<string> untested = UntestedRules();

        List<string> missing = [.. Uncovered().Where(rule => !untested.Contains(rule))];

        Assert.True(missing.Count == 0, $"Live business rules that no test carries, and not in {UntestedRulesPath}:\n" + string.Join("\n", missing));
    }

    [Fact]
    public void The_untested_list_holds_only_live_rules_that_no_test_carries_yet()
    {
        IReadOnlyList<string> uncovered = Uncovered();

        List<string> stale = [.. UntestedRules().Where(rule => !uncovered.Contains(rule))];

        Assert.True(stale.Count == 0, $"Rules in {UntestedRulesPath} that a test now carries, or that are no longer live; remove them:\n" + string.Join("\n", stale));
    }

    [Fact]
    public void Every_untested_rule_names_the_issue_that_will_test_it()
    {
        List<string> unlinked = [.. UntestedEntries().Where(entry => !UntestedEntry().IsMatch(entry))];

        Assert.True(unlinked.Count == 0, $"Entries in {UntestedRulesPath} that are not \"<rule> #<issue>\":\n" + string.Join("\n", unlinked));
    }

    private static IReadOnlyList<string> Uncovered()
    {
        string root = Repository.Root();
        return RuleCoverage.Uncovered(File.ReadAllText(Path.Combine(root, BusinessRulesPath)), TestSources(root));
    }

    private static IReadOnlyList<string> UntestedRules() => [.. UntestedEntries().Select(entry => entry.Split(' ')[0])];

    private static IEnumerable<string> UntestedEntries() =>
        File.ReadAllLines(Path.Combine(Repository.Root(), UntestedRulesPath))
            .Select(line => line.Trim())
            .Where(line => line.Length > 0);

    [GeneratedRegex(@"^BR-[A-Z]+\d+ #\d+$")]
    private static partial Regex UntestedEntry();

    private static IEnumerable<TestSource> TestSources(string root)
    {
        IEnumerable<string> csharp = Directory.EnumerateFiles(Path.Combine(root, "tests"), "*.cs", SearchOption.AllDirectories)
            .Where(file => !IsUnder(root, file, "bin") && !IsUnder(root, file, "obj"));
        IEnumerable<string> web = WebTestFolders
            .Select(folder => Path.Combine(root, folder))
            .SelectMany(folder => Directory.EnumerateFiles(folder, "*.spec.ts", SearchOption.AllDirectories));

        return csharp.Concat(web)
            .Select(file => new TestSource(Path.GetRelativePath(root, file).Replace(Path.DirectorySeparatorChar, '/'), File.ReadAllText(file)));
    }

    private static bool IsUnder(string root, string file, string folderName) =>
        Path.GetRelativePath(root, file).Split(Path.DirectorySeparatorChar).Contains(folderName, StringComparer.Ordinal);
}
