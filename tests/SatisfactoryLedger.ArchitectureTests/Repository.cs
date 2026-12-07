namespace SatisfactoryLedger.ArchitectureTests;

internal static class Repository
{
    private static readonly string[] BuildOutput = ["bin", "obj", "node_modules"];

    public static string Root()
    {
        DirectoryInfo? folder = new(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "SatisfactoryLedger.slnx")))
        {
            folder = folder.Parent;
        }

        return folder?.FullName ?? throw new InvalidOperationException("The repository root (SatisfactoryLedger.slnx) wasn't found");
    }

    public static IEnumerable<string> FilesUnder(string root, string folder, string pattern)
    {
        string start = Path.Combine(root, folder);
        return !Directory.Exists(start)
            ? []
            : Directory.EnumerateFiles(start, pattern, SearchOption.AllDirectories)
                .Select(file => Path.GetRelativePath(root, file).Replace(Path.DirectorySeparatorChar, '/'))
                .Where(path => !path.Split('/').Intersect(BuildOutput, StringComparer.Ordinal).Any());
    }
}
