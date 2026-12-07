namespace SatisfactoryLedger.ArchitectureTests.Comments;

public class NoCommentTests
{
    private const string AllowlistFile = "comment-allowlist.txt";

    private static readonly string[] CSharpFolders = ["src", "tests", "tools"];

    private static readonly string[] SkippedFolders = ["bin", "obj", "node_modules", "Migrations"];

    private static readonly Dictionary<string, SourceLanguage> WebLanguages = new(StringComparer.Ordinal)
    {
        [".html"] = SourceLanguage.Html,
        [".scss"] = SourceLanguage.Scss,
    };

    [Fact]
    public void No_source_file_off_the_allowlist_holds_a_comment()
    {
        string root = RepositoryRoot();
        HashSet<string> allowed = [.. Allowlist(root)];

        List<string> commented =
        [
            .. SourceFiles(root)
                .Where(file => !allowed.Contains(file.Path))
                .Select(file => (file.Path, Comments: CommentFinder.CommentsIn(File.ReadAllText(Path.Combine(root, file.Path)), file.Language)))
                .Where(file => file.Comments.Count > 0)
                .Select(file => $"{file.Path}:{file.Comments[0].Line} {file.Comments[0].Text.Split('\n')[0]}")
                .Order(StringComparer.Ordinal),
        ];

        Assert.True(commented.Count == 0, "Comments in files off the allowlist (ADR-0036):\n" + string.Join("\n", commented));
    }

    [Fact]
    public void Every_file_on_the_allowlist_still_holds_a_comment()
    {
        string root = RepositoryRoot();
        Dictionary<string, SourceLanguage> checkable = SourceFiles(root).ToDictionary(file => file.Path, file => file.Language, StringComparer.Ordinal);

        List<string> stale =
        [
            .. Allowlist(root).Where(path =>
                !File.Exists(Path.Combine(root, path))
                || (checkable.TryGetValue(path, out SourceLanguage language)
                    && CommentFinder.CommentsIn(File.ReadAllText(Path.Combine(root, path)), language).Count == 0)),
        ];

        Assert.True(stale.Count == 0, $"Take these off {AllowlistFile}:\n" + string.Join("\n", stale));
    }

    [Fact]
    public void The_allowlist_is_sorted()
    {
        string[] allowlist = Allowlist(RepositoryRoot());

        Assert.Equal(allowlist.Order(StringComparer.Ordinal), allowlist);
    }

    private static string[] Allowlist(string root) =>
    [
        .. File.ReadAllLines(Path.Combine(root, AllowlistFile)).Where(line => line.Length > 0),
    ];

    private static IEnumerable<(string Path, SourceLanguage Language)> SourceFiles(string root)
    {
        IEnumerable<(string, SourceLanguage)> csharp = CSharpFolders
            .SelectMany(folder => FilesUnder(root, folder, "*.cs"))
            .Select(path => (path, SourceLanguage.CSharp));

        IEnumerable<(string, SourceLanguage)> web = WebLanguages
            .SelectMany(language => FilesUnder(root, "web/src", "*" + language.Key)
                .Where(path => !path.StartsWith("web/src/app/api/", StringComparison.Ordinal))
                .Select(path => (path, language.Value)));

        return csharp.Concat(web);
    }

    private static IEnumerable<string> FilesUnder(string root, string folder, string pattern)
    {
        string start = Path.Combine(root, folder);
        return !Directory.Exists(start)
            ? []
            : Directory.EnumerateFiles(start, pattern, SearchOption.AllDirectories)
                .Select(file => Path.GetRelativePath(root, file).Replace(Path.DirectorySeparatorChar, '/'))
                .Where(path => !path.Split('/').Intersect(SkippedFolders, StringComparer.Ordinal).Any());
    }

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
