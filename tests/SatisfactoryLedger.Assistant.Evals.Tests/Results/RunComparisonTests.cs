using System.Text.Json;

using SatisfactoryLedger.Assistant.Evals.Checks;
using SatisfactoryLedger.Assistant.Evals.Results;

namespace SatisfactoryLedger.Assistant.Evals.Tests.Results;

/// <summary>
/// Keep or drop (ADR-0035, issue #120): a run is compared with the previous committed run on the cases whose prompt
/// changed only, their answers pooled per check, so Qwen's noise on a case the change didn't touch can't fail a proposal.
/// A pooled rate that fell is confirmed by a second run of those cases. Fixed runs, no model.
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
    public void The_changed_cases_answers_are_pooled_per_check_so_one_case_s_fall_can_be_made_up_by_another()
    {
        EvalRun before = Run(Case("bottleneck", "old", Check.Cause), Case("unclear", "old"));
        EvalRun after = Run(Case("bottleneck", "new"), Case("unclear", "new", Check.Cause));

        RunComparison comparison = RunComparison.Of("the previous run", before, after);

        Assert.Empty(comparison.Falls);
        Assert.Equal(["bottleneck", "unclear"], comparison.Changed);
    }

    [Fact]
    public void A_pooled_rate_that_fell_is_a_fall_of_that_check()
    {
        EvalRun before = Run(Case("bottleneck", "old"), Case("unclear", "old"));
        EvalRun after = Run(Case("bottleneck", "new", Check.Cause), Case("unclear", "new"));

        RunComparison comparison = RunComparison.Of("the previous run", before, after);

        PooledRate fall = Assert.Single(comparison.Falls);
        Assert.Equal((Check.Cause, 1, 0.8333), (fall.Check, fall.Before, fall.After));
    }

    [Fact]
    public void A_case_whose_prompt_is_unchanged_is_left_out_of_the_pool()
    {
        EvalRun before = Run(Case("bottleneck", "old"), Case("unclear", "same"));
        EvalRun after = Run(Case("bottleneck", "new"), Case("unclear", "same", Check.Sentences, Check.Cause));

        RunComparison comparison = RunComparison.Of("the previous run", before, after);

        Assert.Empty(comparison.Falls);
        Assert.Equal(["bottleneck"], comparison.Changed);
    }

    [Fact]
    public void Against_a_run_made_before_cases_recorded_their_prompt_every_case_is_changed()
    {
        EvalRun before = Run(Case("bottleneck", null), Case("unclear", null, Check.Names));
        EvalRun after = Run(Case("bottleneck", "same"), Case("unclear", "same", Check.Names, Check.Cause));

        RunComparison comparison = RunComparison.Of("the previous run", before, after);

        Assert.Equal(["bottleneck", "unclear"], comparison.Changed);
        Assert.Equal([Check.Cause], comparison.Falls.Select(fall => fall.Check));
    }

    [Fact]
    public void A_case_the_previous_run_lacks_is_changed_but_left_out_of_the_pool()
    {
        EvalRun after = Run(Case("bottleneck", "same"), Case("two starts", "new", Check.Sentences));

        RunComparison comparison = RunComparison.Of("the previous run", Run(Case("bottleneck", "same")), after);

        Assert.Empty(comparison.Falls);
        Assert.Equal(["two starts"], comparison.Changed);
        Assert.Empty(comparison.Pooled);
    }

    [Fact]
    public async Task With_no_pooled_rate_fallen_the_change_is_kept_and_no_confirm_run_is_made()
    {
        EvalRun before = Run(Case("bottleneck", "old"));
        EvalRun after = Run(Case("bottleneck", "new"));
        List<IReadOnlyList<string>> reruns = [];

        RunComparison comparison = await RunComparison.JudgeAsync("the previous run", before, after, cases =>
        {
            reruns.Add(cases);
            return Task.FromResult(after);
        });

        Assert.True(comparison.Keep);
        Assert.Empty(reruns);
        Assert.Null(comparison.Confirm);
    }

    [Fact]
    public async Task A_fall_the_confirm_run_does_not_repeat_keeps_the_change()
    {
        EvalRun before = Run(Case("bottleneck", "old"), Case("unclear", "old"), Case("idle", "same"));
        EvalRun after = Run(Case("bottleneck", "new", Check.Cause), Case("unclear", "new"), Case("idle", "same"));
        List<IReadOnlyList<string>> reruns = [];

        RunComparison comparison = await RunComparison.JudgeAsync("the previous run", before, after, cases =>
        {
            reruns.Add(cases);
            return Task.FromResult(Run(Case("bottleneck", "new"), Case("unclear", "new")));
        });

        Assert.True(comparison.Keep);
        Assert.Equal([["bottleneck", "unclear"]], reruns);
        Assert.Equal([Check.Cause], comparison.Falls.Select(fall => fall.Check));
        Assert.DoesNotContain(comparison.Confirm!, rate => rate.Fell);
    }

    [Fact]
    public async Task A_fall_the_confirm_run_repeats_drops_the_change()
    {
        EvalRun before = Run(Case("bottleneck", "old"), Case("unclear", "old"));
        EvalRun after = Run(Case("bottleneck", "new", Check.Cause), Case("unclear", "new"));

        RunComparison comparison = await RunComparison.JudgeAsync("the previous run", before, after,
            _ => Task.FromResult(Run(Case("bottleneck", "new"), Case("unclear", "new", Check.Cause))));

        Assert.False(comparison.Keep);
    }

    [Fact]
    public async Task A_confirm_run_that_falls_on_another_check_only_does_not_confirm_the_fall()
    {
        EvalRun before = Run(Case("bottleneck", "old"));
        EvalRun after = Run(Case("bottleneck", "new", Check.Cause));

        RunComparison comparison = await RunComparison.JudgeAsync("the previous run", before, after,
            _ => Task.FromResult(Run(Case("bottleneck", "new", Check.Names))));

        Assert.True(comparison.Keep);
    }

    [Fact]
    public async Task The_verdict_gives_the_pooled_rates_of_both_runs_and_keep_or_drop()
    {
        EvalRun before = Run(Case("bottleneck", "old"), Case("unclear", "same"));
        EvalRun after = Run(Case("bottleneck", "new", Check.Cause), Case("unclear", "same", Check.Names));

        RunComparison comparison = await RunComparison.JudgeAsync("2026-11-29T08-18-12Z.json", before, after,
            _ => Task.FromResult(Run(Case("bottleneck", "new", Check.Cause))));

        Assert.Equal(
            [
                "Against 2026-11-29T08-18-12Z.json, the prompt changed for 1 case(s): bottleneck. Pooled over 1 case(s), then and now, and in the confirm run:",
                "  numbers: 100% to 100%, confirm 100%",
                "  names: 100% to 100%, confirm 100%",
                "  cause: 100% to 67% (fell), confirm 67% (fell)",
                "  panel: 100% to 100%, confirm 100%",
                "  sentences: 100% to 100%, confirm 100%",
                "Drop: a check's pooled rate fell, and fell again in the confirm run.",
            ],
            comparison.Verdict());
    }

    [Fact]
    public void Without_a_confirm_run_the_verdict_gives_the_pooled_rates_and_keeps()
    {
        EvalRun before = Run(Case("bottleneck", "old"), Case("two starts", "old", Check.Sentences));
        EvalRun after = Run(Case("bottleneck", "new"), Case("two starts", "new"), Case("generators", "new", Check.Names));

        IReadOnlyList<string> verdict = RunComparison.Of("the previous run", before, after).Verdict();

        Assert.Equal(
            [
                "Against the previous run, the prompt changed for 3 case(s): bottleneck, two starts, generators. Pooled over 2 case(s), then and now:",
                "  numbers: 100% to 100%",
                "  names: 100% to 100%",
                "  cause: 100% to 100%",
                "  panel: 100% to 100%",
                "  sentences: 83% to 100%",
                "Keep: no check's pooled rate fell.",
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

    [Fact]
    public void With_only_new_cases_changed_the_verdict_says_there_is_nothing_to_compare()
    {
        IReadOnlyList<string> verdict = RunComparison.Of("the previous run", Run(Case("bottleneck", "same")), Run(Case("bottleneck", "same"), Case("two starts", "new"))).Verdict();

        Assert.Equal(["Against the previous run, the prompt changed for 1 case(s): two starts. None of them is in it: nothing to compare, so keep."], verdict);
    }
}
