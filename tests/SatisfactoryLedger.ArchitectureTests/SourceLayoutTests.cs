using System.Text.RegularExpressions;

namespace SatisfactoryLedger.ArchitectureTests;

public partial class SourceLayoutTests
{
    private static readonly string[] SourceFolders = ["src", "tests", "tools"];

    private static readonly Dictionary<string, (string Namespace, string Reason)> OtherNamespaces = new(StringComparer.Ordinal)
    {
        ["src/SatisfactoryLedger.ServiceDefaults/Extensions.cs"] =
            ("Microsoft.Extensions.Hosting", "Aspire's template: in this namespace, builder.AddServiceDefaults() works without a using"),
    };

    [Fact]
    public void Every_namespace_follows_its_project_and_folder()
    {
        string root = Repository.Root();
        List<string> wrong = [];

        foreach (string project in SourceFolders
                     .Select(folder => Path.Combine(root, folder))
                     .Where(Directory.Exists)
                     .SelectMany(folder => Directory.EnumerateFiles(folder, "*.csproj", SearchOption.AllDirectories)))
        {
            string projectFolder = Path.GetDirectoryName(project)!;
            string rootNamespace = Path.GetFileNameWithoutExtension(project);

            foreach (string file in Directory.EnumerateFiles(projectFolder, "*.cs", SearchOption.AllDirectories)
                         .Where(file => !IsBuildOutput(projectFolder, file)))
            {
                Match declared = Namespace().Match(File.ReadAllText(file));
                bool topLevelStatements = !declared.Success;
                if (topLevelStatements)
                {
                    continue;
                }

                string folder = Path.GetRelativePath(projectFolder, Path.GetDirectoryName(file)!);
                string expected = folder == "." ? rootNamespace : $"{rootNamespace}.{folder.Replace(Path.DirectorySeparatorChar, '.')}";
                string relative = Path.GetRelativePath(root, file).Replace(Path.DirectorySeparatorChar, '/');
                if (OtherNamespaces.TryGetValue(relative, out (string Namespace, string Reason) other))
                {
                    expected = other.Namespace;
                }

                if (declared.Groups["name"].Value != expected)
                {
                    wrong.Add($"{Path.GetRelativePath(root, file)}: namespace {declared.Groups["name"].Value}, expected {expected}");
                }
            }
        }

        Assert.True(wrong.Count == 0, "Namespaces that don't follow their folder:\n" + string.Join("\n", wrong));
    }

    private static readonly string[] SimulationUsers =
    [
        "SatisfactoryLedger.AnalysisService",
        "SatisfactoryLedger.ArchitectureTests",
        "SatisfactoryLedger.World.Simulation.Tests",
    ];

    [Fact]
    public void Only_the_analysis_service_and_the_simulations_own_tests_reference_the_simulation()
    {
        string root = Repository.Root();

        List<string> referencing =
        [
            .. SourceFolders
                .Select(folder => Path.Combine(root, folder))
                .Where(Directory.Exists)
                .SelectMany(folder => Directory.EnumerateFiles(folder, "*.csproj", SearchOption.AllDirectories))
                .Where(project => File.ReadAllText(project).Contains("SatisfactoryLedger.World.Simulation.csproj", StringComparison.Ordinal))
                .Select(project => Path.GetFileNameWithoutExtension(project))
                .Order(StringComparer.Ordinal),
        ];

        Assert.Equal(SimulationUsers, referencing);
    }

    [Fact]
    public void Only_the_eval_tool_s_own_tests_and_these_reference_it()
    {
        string root = Repository.Root();

        List<string> referencing =
        [
            .. SourceFolders
                .Select(folder => Path.Combine(root, folder))
                .Where(Directory.Exists)
                .SelectMany(folder => Directory.EnumerateFiles(folder, "*.csproj", SearchOption.AllDirectories))
                .Where(project => File.ReadAllText(project).Contains("SatisfactoryLedger.Assistant.Evals.csproj", StringComparison.Ordinal))
                .Select(project => Path.GetFileNameWithoutExtension(project))
                .Order(StringComparer.Ordinal),
        ];

        Assert.Equal(["SatisfactoryLedger.ArchitectureTests", "SatisfactoryLedger.Assistant.Evals.Tests"], referencing);
    }

    private static bool IsBuildOutput(string projectFolder, string file)
    {
        string first = Path.GetRelativePath(projectFolder, file).Split(Path.DirectorySeparatorChar)[0];
        return first is "bin" or "obj";
    }

    [GeneratedRegex(@"^namespace\s+(?<name>[\w.]+)\s*;", RegexOptions.Multiline)]
    private static partial Regex Namespace();
}
