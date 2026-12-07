namespace SatisfactoryLedger.ArchitectureTests;

public class RuleCoverageOverTheTreeTests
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

    private static IReadOnlyList<string> Uncovered()
    {
        string root = RepositoryRoot();
        return RuleCoverage.Uncovered(File.ReadAllText(Path.Combine(root, BusinessRulesPath)), TestSources(root));
    }

    private static IReadOnlyList<string> UntestedRules() =>
    [
        .. File.ReadAllLines(Path.Combine(RepositoryRoot(), UntestedRulesPath))
            .Select(line => line.Trim())
            .Where(line => line.Length > 0),
    ];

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

    private static string RepositoryRoot()
    {
        DirectoryInfo? folder = new(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "SatisfactoryLedger.slnx")))
        {
            folder = folder.Parent;
        }

        return folder?.FullName ?? throw new InvalidOperationException("The repository root (SatisfactoryLedger.slnx) wasn't found");
    }
}
