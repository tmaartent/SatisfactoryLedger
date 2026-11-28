using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SatisfactoryLedger.Assistant.Evals.Results;

/// <summary>
/// A feature's committed results (ADR-0035): its runs in <c>runs/</c>, each named after when it started, and its
/// <c>baseline.json</c>. Written as indented JSON with text as it reads, so a diff of two runs shows what changed.
/// </summary>
internal sealed class EvalResults(string folder)
{
    /// <summary>The feature the eval set has cases for so far; another adds its own folder beside it.</summary>
    public const string ExplainAFinding = "explain-a-finding";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        // The checks by name ("numbers"), as values and as keys.
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public string Folder { get; } = folder;

    private string Runs => Path.Combine(Folder, "runs");

    private string BaselineFile => Path.Combine(Folder, "baseline.json");

    /// <summary>A feature's results as committed: evals/&lt;feature&gt;/ at the repository's root.</summary>
    public static EvalResults Committed(string feature) => new(Path.Combine(RepositoryRoot(), "evals", feature));

    /// <summary>
    /// Where a trial of some cases goes (--case): beside the runs, git-ignored, so the guardrail never reads it.
    /// </summary>
    public EvalResults Trials() => new(Path.Combine(Folder, "trials"));

    /// <summary>The runs' files, oldest first: their names are when each started, in UTC.</summary>
    public IReadOnlyList<string> RunFiles() =>
        Directory.Exists(Runs) ? [.. Directory.EnumerateFiles(Runs, "*.json").Order(StringComparer.Ordinal)] : [];

    public static EvalRun ReadRun(string file) =>
        JsonSerializer.Deserialize<EvalRun>(File.ReadAllText(file), Json) ?? throw new JsonException($"{file} holds no run.");

    /// <summary>The baseline; none before the first is written.</summary>
    public Baseline? ReadBaseline() =>
        File.Exists(BaselineFile)
            ? JsonSerializer.Deserialize<Baseline>(File.ReadAllText(BaselineFile), Json) ?? throw new JsonException($"{BaselineFile} holds no baseline.")
            : null;

    /// <returns>The run's file.</returns>
    public string Write(EvalRun run)
    {
        Directory.CreateDirectory(Runs);
        string file = Path.Combine(Runs, $"{run.StartedAt.UtcDateTime:yyyy-MM-ddTHH-mm-ssZ}.json");
        File.WriteAllText(file, JsonSerializer.Serialize(run, Json) + "\n");
        return file;
    }

    public void WriteBaseline(Baseline baseline)
    {
        Directory.CreateDirectory(Folder);
        File.WriteAllText(BaselineFile, JsonSerializer.Serialize(baseline, Json) + "\n");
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
