using System.Text.Json;

using SatisfactoryLedger.Assistant.Evals.Checks;
using SatisfactoryLedger.Assistant.Evals.Results;

namespace SatisfactoryLedger.Assistant.Evals.Tests.Results;

/// <summary>
/// Keep or drop (ADR-0035, issue #120): a run is compared with the previous committed run on the cases whose prompt
/// changed only, so Qwen's noise on a case the change didn't touch can't fail a proposal. Fixed runs.
/// </summary>
public class RunComparisonTests
{
    private static readonly DateTimeOffset Monday = new(2026, 11, 30, 9, 0, 0, TimeSpan.Zero);

    private static AnswerResult Answer(int repeat, params Check[] failing) =>
        new(repeat, "An answer.", [1200], ExplanationChecks.All.ToDictionary(check => check, check => !failing.Contains(check)), new Dictionary<Check, string>());

    /// <summary>A case read with the prompt named, its first answer failing the checks named, the other two passing all.</summary>
    private static CaseResult Case(string name, string? prompt, params Check[] failing) =>
        CaseResult.Of(name, "A story.", JsonDocument.Parse("{}").RootElement, [Answer(1, failing), Answer(2), Answer(3)], prompt);

    private static EvalRun Run(params CaseResult[] cases) => EvalRun.Of(Monday, "qwen2.5:7b", "the-run's-prompt", 3, cases);

    [Fact]
    public void A_case_whose_prompt_changed_and_that_fell_on_a_check_drops_the_change()
    {
        EvalRun before = Run(Case("bottleneck", "old"), Case("unclear", "same"));
        EvalRun after = Run(Case("bottleneck", "new", Check.Cause), Case("unclear", "same"));

        RunComparison comparison = RunComparison.Of("the previous run", before, after);

        Assert.False(comparison.Keep);
        Fall fall = Assert.Single(comparison.Falls);
        Assert.Equal(("bottleneck", Check.Cause, 1, 0.6667), (fall.Case, fall.Check, fall.Before, fall.After));
        Assert.Equal(["bottleneck"], comparison.Changed);
    }

    [Fact]
    public void A_case_whose_prompt_is_unchanged_can_fall_without_dropping_the_change()
    {
        EvalRun before = Run(Case("bottleneck", "old"), Case("unclear", "same"));
        EvalRun after = Run(Case("bottleneck", "new"), Case("unclear", "same", Check.Sentences, Check.Cause));

        RunComparison comparison = RunComparison.Of("the previous run", before, after);

        Assert.True(comparison.Keep);
        Assert.Equal(["bottleneck"], comparison.Changed);
    }

    [Fact]
    public void Against_a_run_made_before_cases_recorded_their_prompt_every_case_is_changed()
    {
        EvalRun before = Run(Case("bottleneck", null), Case("unclear", null, Check.Names));
        EvalRun after = Run(Case("bottleneck", "same"), Case("unclear", "same", Check.Names, Check.Cause));

        RunComparison comparison = RunComparison.Of("the previous run", before, after);

        Assert.Equal(["bottleneck", "unclear"], comparison.Changed);
        Assert.Equal([("unclear", Check.Cause)], comparison.Falls.Select(fall => (fall.Case, fall.Check)));
    }

    [Fact]
    public void A_case_the_previous_run_lacks_is_changed_but_can_not_fall()
    {
        EvalRun after = Run(Case("bottleneck", "same"), Case("two starts", "new", Check.Sentences));

        RunComparison comparison = RunComparison.Of("the previous run", Run(Case("bottleneck", "same")), after);

        Assert.True(comparison.Keep);
        Assert.Equal(["two starts"], comparison.Changed);
    }

    [Fact]
    public void The_verdict_names_the_changed_cases_and_says_per_check_whether_one_fell()
    {
        EvalRun before = Run(Case("bottleneck", "old"), Case("unclear", "same"));
        EvalRun after = Run(Case("bottleneck", "new", Check.Cause), Case("unclear", "same", Check.Names));

        IReadOnlyList<string> verdict = RunComparison.Of("2026-11-29T08-18-12Z.json", before, after).Verdict();

        Assert.Equal(
            [
                "Against 2026-11-29T08-18-12Z.json, the prompt changed for 1 case(s): bottleneck.",
                "  numbers: none fell",
                "  names: none fell",
                "  cause: fell in bottleneck (100% to 67%)",
                "  panel: none fell",
                "  sentences: none fell",
                "Drop: a check fell in a case the change touched.",
            ],
            verdict);
    }

    [Fact]
    public void With_no_case_changed_the_verdict_says_there_is_nothing_to_judge()
    {
        EvalRun same = Run(Case("bottleneck", "same"));

        IReadOnlyList<string> verdict = RunComparison.Of("the previous run", same, Run(Case("bottleneck", "same", Check.Cause))).Verdict();

        Assert.Equal(["Against the previous run, no case's prompt changed: nothing to keep or drop."], verdict);
    }
}
