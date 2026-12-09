using System.Text.Json;

using SatisfactoryLedger.Assistant.Evals.Checks;
using SatisfactoryLedger.Assistant.Evals.Results;

namespace SatisfactoryLedger.Assistant.Evals.Tests.Results;

public class RunComparisonTests
{
    private static readonly DateTimeOffset Monday = new(2026, 11, 30, 9, 0, 0, TimeSpan.Zero);

    private static AnswerResult Answer(int repeat, params Check[] failing) =>
        new(repeat, "An answer.", [1200], ExplanationChecks.All.ToDictionary(check => check, check => !failing.Contains(check)), new Dictionary<Check, string>());

    private static CaseResult Case(string name, string? prompt, params Check[] failing) =>
        CaseResult.Of(name, "A story.", JsonDocument.Parse("{}").RootElement, [Answer(1, failing), Answer(2), Answer(3)], prompt);

    private static EvalRun Run(params CaseResult[] cases) => EvalRun.Of(Monday, "qwen2.5:7b", "the-run's-prompt", 3, cases);

    private static CaseResult Judged(string name, string prompt, int faithful, int nextStepFollows, params Check[] failing) =>
        CaseResult.Of(
            name,
            "A story.",
            JsonDocument.Parse("{}").RootElement,
            [.. Enumerable.Range(1, 3).Select(repeat => Answer(repeat, repeat == 1 ? failing : []) with { Judgement = new Judgement(repeat <= faithful, repeat <= nextStepFollows, "A reason.") })],
            prompt);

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

    [Fact]
    public void On_judged_runs_a_rise_in_faithful_keeps_the_change()
    {
        EvalRun before = Run(Judged("bottleneck", "old", faithful: 1, nextStepFollows: 2));
        EvalRun after = Run(Judged("bottleneck", "new", faithful: 2, nextStepFollows: 2));

        RunComparison comparison = RunComparison.Of("the previous run", before, after);

        Assert.NotNull(comparison.Judged);
        Assert.True(comparison.Keep);
    }

    [Fact]
    public void On_judged_runs_a_fall_in_the_cause_check_gives_way_to_a_rise_in_faithful()
    {
        EvalRun before = Run(Judged("bottleneck", "old", faithful: 1, nextStepFollows: 2));
        EvalRun after = Run(Judged("bottleneck", "new", faithful: 2, nextStepFollows: 2, Check.Cause));

        RunComparison comparison = RunComparison.Of("the previous run", before, after);

        Assert.Equal([Check.Cause], comparison.Falls.Select(fall => fall.Check));
        Assert.True(comparison.Keep);
    }

    [Theory]
    [InlineData(2, 2, 1, 3)]
    [InlineData(2, 2, 2, 3)]
    [InlineData(1, 2, 3, 1)]
    public void On_judged_runs_faithful_that_did_not_rise_or_next_step_follows_that_fell_drops_the_change(int faithfulThen, int nextStepThen, int faithfulNow, int nextStepNow)
    {
        EvalRun before = Run(Judged("bottleneck", "old", faithfulThen, nextStepThen));
        EvalRun after = Run(Judged("bottleneck", "new", faithfulNow, nextStepNow));

        Assert.False(RunComparison.Of("the previous run", before, after).Keep);
    }

    [Fact]
    public void On_judged_runs_another_check_still_gates_a_rise_in_faithful()
    {
        EvalRun before = Run(Judged("bottleneck", "old", faithful: 1, nextStepFollows: 2));
        EvalRun after = Run(Judged("bottleneck", "new", faithful: 3, nextStepFollows: 3, Check.Names));

        Assert.False(RunComparison.Of("the previous run", before, after).Keep);
    }

    [Fact]
    public void With_one_run_not_judged_in_full_the_code_checks_decide_as_before()
    {
        EvalRun before = Run(Judged("bottleneck", "old", faithful: 1, nextStepFollows: 2), Case("unclear", "old"));
        EvalRun after = Run(Judged("bottleneck", "new", faithful: 3, nextStepFollows: 3, Check.Cause), Judged("unclear", "new", faithful: 3, nextStepFollows: 3));

        RunComparison comparison = RunComparison.Of("the previous run", before, after);

        Assert.Null(comparison.Judged);
        Assert.False(comparison.Keep);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_run_without_judgements_falls_back_to_the_code_checks(bool causeFell)
    {
        EvalRun before = Run(Judged("bottleneck", "old", faithful: 1, nextStepFollows: 2));
        EvalRun after = Run(causeFell ? Case("bottleneck", "new", Check.Cause) : Case("bottleneck", "new"));

        RunComparison comparison = RunComparison.Of("the previous run", before, after);

        Assert.Null(comparison.Judged);
        Assert.Equal(!causeFell, comparison.Keep);
    }

    [Fact]
    public void A_confirm_run_recorded_without_every_check_is_left_out()
    {
        EvalRun before = Run(Judged("bottleneck", "old", faithful: 1, nextStepFollows: 2));
        EvalRun after = Run(Judged("bottleneck", "new", faithful: 2, nextStepFollows: 2, Check.Names)) with
        {
            Confirm = new ConfirmRun("the previous run", new Dictionary<Check, double> { [Check.Names] = 1.0 }),
        };

        Assert.Null(RunComparison.Of("the previous run", before, after).Confirm);
    }

    [Fact]
    public void A_case_whose_prompt_is_unchanged_needs_no_judgement()
    {
        EvalRun before = Run(Judged("bottleneck", "old", faithful: 1, nextStepFollows: 2), Case("unclear", "same"));
        EvalRun after = Run(Judged("bottleneck", "new", faithful: 2, nextStepFollows: 2), Case("unclear", "same"));

        Assert.NotNull(RunComparison.Of("the previous run", before, after).Judged);
    }

    [Fact]
    public async Task The_runner_records_the_confirm_run_so_a_later_verdict_reads_it()
    {
        EvalRun before = Run(Judged("bottleneck", "old", faithful: 1, nextStepFollows: 2));
        RunComparison atTheRun = await RunComparison.JudgeAsync("the previous run", before, Run(Case("bottleneck", "new", Check.Names)),
            _ => Task.FromResult(Run(Case("bottleneck", "new"))));

        EvalRun judgedLater = Run(Judged("bottleneck", "new", faithful: 2, nextStepFollows: 2, Check.Names)) with { Confirm = atTheRun.Recorded };
        RunComparison later = RunComparison.Of("the previous run", before, judgedLater);

        Assert.Equal("the previous run", atTheRun.Recorded!.Against);
        Assert.Equal(1.0, atTheRun.Recorded.PassRates[Check.Names]);
        Assert.NotNull(later.Confirm);
        Assert.True(later.Keep);
    }

    [Fact]
    public void A_confirm_run_recorded_against_another_run_is_left_out()
    {
        EvalRun before = Run(Judged("bottleneck", "old", faithful: 1, nextStepFollows: 2));
        EvalRun after = Run(Judged("bottleneck", "new", faithful: 2, nextStepFollows: 2, Check.Names)) with
        {
            Confirm = new ConfirmRun("an older run", ExplanationChecks.All.ToDictionary(check => check, _ => 1.0)),
        };

        RunComparison comparison = RunComparison.Of("the previous run", before, after);

        Assert.Null(comparison.Confirm);
        Assert.False(comparison.Keep);
    }

    [Fact]
    public void The_judged_verdict_gives_the_judged_rates_and_says_it_is_judged()
    {
        EvalRun before = Run(Judged("bottleneck", "old", faithful: 1, nextStepFollows: 2));
        EvalRun after = Run(Judged("bottleneck", "new", faithful: 2, nextStepFollows: 2, Check.Cause));

        IReadOnlyList<string> verdict = RunComparison.Of("the previous run", before, after).Verdict();

        Assert.Equal(
            [
                "Against the previous run, the prompt changed for 1 case(s): bottleneck. Pooled over 1 case(s), then and now, judged in both runs:",
                "  numbers: 100% to 100%",
                "  names: 100% to 100%",
                "  cause: 100% to 67% (fell, gives way to faithful)",
                "  panel: 100% to 100%",
                "  sentences: 100% to 100%",
                "  faithful: 33% to 67% (rose)",
                "  next step follows: 67% to 67%",
                "Keep, on the judgements: faithful rose, next step follows didn't fall, and no other check's pooled rate fell.",
            ],
            verdict);
    }

    [Theory]
    [InlineData(2, 3, "Drop, on the judgements: faithful didn't rise.")]
    [InlineData(3, 1, "Drop, on the judgements: next step follows fell.")]
    public void The_judged_verdict_says_why_it_drops(int faithful, int nextStepFollows, string last)
    {
        EvalRun before = Run(Judged("bottleneck", "old", faithful: 2, nextStepFollows: 2));
        EvalRun after = Run(Judged("bottleneck", "new", faithful, nextStepFollows));

        Assert.Equal(last, RunComparison.Of("the previous run", before, after).Verdict()[^1]);
    }

    [Fact]
    public void The_judged_verdict_drops_on_another_check_that_fell()
    {
        EvalRun before = Run(Judged("bottleneck", "old", faithful: 1, nextStepFollows: 2));
        EvalRun after = Run(Judged("bottleneck", "new", faithful: 3, nextStepFollows: 3, Check.Names));

        Assert.Equal("Drop, on the judgements: a check other than cause fell.", RunComparison.Of("the previous run", before, after).Verdict()[^1]);
    }

    [Fact]
    public void Against_a_judged_run_the_verdict_of_a_run_not_yet_judged_says_to_judge_it()
    {
        EvalRun before = Run(Judged("bottleneck", "old", faithful: 1, nextStepFollows: 2));

        IReadOnlyList<string> verdict = RunComparison.Of("the previous run", before, Run(Case("bottleneck", "new"))).Verdict();

        Assert.Equal(
            [
                "Keep: no check's pooled rate fell.",
                "The previous run is judged: judge the changed cases in this run, then take the verdict again with --verdict.",
            ],
            verdict.TakeLast(2));
    }
}
