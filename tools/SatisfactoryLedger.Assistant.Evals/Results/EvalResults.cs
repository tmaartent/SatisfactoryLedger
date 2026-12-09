using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SatisfactoryLedger.Assistant.Evals.Results;

internal sealed class EvalResults(string folder)
{
    public const string ExplainAFinding = "explain-a-finding";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public string Folder { get; } = folder;

    private string Runs => Path.Combine(Folder, "runs");

    private string BaselineFile => Path.Combine(Folder, "baseline.json");

    public static EvalResults Committed(string feature) => new(Path.Combine(RepositoryRoot(), "evals", feature));

    public EvalResults Trials() => new(Path.Combine(Folder, "trials"));

    public IReadOnlyList<string> RunFiles() =>
        Directory.Exists(Runs) ? [.. Directory.EnumerateFiles(Runs, "*.json").Order(StringComparer.Ordinal)] : [];

    public string? RunBefore(string file) =>
        RunFiles().LastOrDefault(run => string.CompareOrdinal(Path.GetFileName(run), Path.GetFileName(file)) < 0);

    public static EvalRun ReadRun(string file) =>
        JsonSerializer.Deserialize<EvalRun>(File.ReadAllText(file), Json) ?? throw new JsonException($"{file} holds no run.");

    public Baseline? ReadBaseline() =>
        File.Exists(BaselineFile)
            ? JsonSerializer.Deserialize<Baseline>(File.ReadAllText(BaselineFile), Json) ?? throw new JsonException($"{BaselineFile} holds no baseline.")
            : null;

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
