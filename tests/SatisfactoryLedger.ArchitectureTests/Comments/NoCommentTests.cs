namespace SatisfactoryLedger.ArchitectureTests.Comments;

public class NoCommentTests
{
    private static readonly string[] CSharpFolders = ["src", "tests", "tools"];

    private static readonly string[] SkippedFolders = ["bin", "obj", "node_modules", "Migrations"];

    private static readonly Dictionary<string, SourceLanguage> WebLanguages = new(StringComparer.Ordinal)
    {
        [".html"] = SourceLanguage.Html,
        [".scss"] = SourceLanguage.Scss,
    };

    [Fact]
    public void No_source_file_holds_a_comment()
    {
        string root = Repository.Root();

        List<string> commented =
        [
            .. SourceFiles(root)
                .Select(file => (file.Path, Comments: CommentFinder.CommentsIn(File.ReadAllText(Path.Combine(root, file.Path)), file.Language)))
                .Where(file => file.Comments.Count > 0)
                .Select(file => $"{file.Path}:{file.Comments[0].Line} {file.Comments[0].Text.Split('\n')[0]}")
                .Order(StringComparer.Ordinal),
        ];

        Assert.True(commented.Count == 0, "Comments in source files (ADR-0036):\n" + string.Join("\n", commented));
    }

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
}
