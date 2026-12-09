using System.Text.Json;

using SatisfactoryLedger.Assistant.Evals.Checks;
using SatisfactoryLedger.Assistant.Evals.Results;

namespace SatisfactoryLedger.Assistant.Evals.Tests.Results;

public sealed class EvalResultsTests : IDisposable
{
    private static readonly DateTimeOffset Monday = new(2026, 11, 30, 9, 0, 0, TimeSpan.Zero);

    private readonly EvalResults _results = new(Path.Combine(Path.GetTempPath(), "eval-results", Guid.NewGuid().ToString("N")));

    public void Dispose()
    {
        if (Directory.Exists(_results.Folder))
        {
            Directory.Delete(_results.Folder, recursive: true);
        }
    }

    private static EvalRun Run(DateTimeOffset startedAt) =>
        EvalRun.Of(startedAt, "qwen2.5:7b", "the-prompt", 1, [CaseResult.Of("bottleneck", "A story.", JsonDocument.Parse("{}").RootElement, [], "the-case's-prompt")]);

    [Fact]
    public void The_run_before_a_run_is_the_committed_run_just_before_it()
    {
        string first = _results.Write(Run(Monday));
        string second = _results.Write(Run(Monday.AddHours(1)));
        string third = _results.Write(Run(Monday.AddHours(2)));

        Assert.Equal(second, _results.RunBefore(third));
        Assert.Equal(first, _results.RunBefore(second));
        Assert.Null(_results.RunBefore(first));
    }

    [Fact]
    public void A_run_keeps_its_confirm_run_when_written_and_read_again()
    {
        var confirm = new ConfirmRun("2026-11-29T14-14-53Z.json", ExplanationChecks.All.ToDictionary(check => check, _ => 0.5));

        EvalRun read = EvalResults.ReadRun(_results.Write(Run(Monday) with { Confirm = confirm }));

        Assert.Equal(confirm.Against, read.Confirm!.Against);
        Assert.Equal(confirm.PassRates, read.Confirm.PassRates);
    }
}
