using System.Text.Json;

using SatisfactoryLedger.Assistant.Evals.Checks;
using SatisfactoryLedger.Assistant.Evals.Results;

namespace SatisfactoryLedger.Assistant.Evals.Tests.Results;

/// <summary>
/// A committed run graded anew by the current checks, without the model (--regrade): only the check outcomes and the
/// pass rates that follow from them change; the answers, latencies, fingerprint, judgements and proposals stay.
/// </summary>
public class EvalRunRegradeTests
{
    private static readonly JsonElement TooFewSmelters = JsonDocument.Parse("""
        {
          "building": "Constructor", "recipe": "Iron Plate", "machines": 1, "traced": 1,
          "starts": [{ "cause": "tooFewProducers", "causeTerm": "too few producers", "item": "Iron Ingot", "at": [{ "building": "Smelter", "count": 1 }], "path": [] }]
        }
        """).RootElement;

    private static readonly PlainWords Words = PlainWords.Read("""
        **Cause** (of a start):
        - *too few producers*: the producers run at full speed. **In plain words:** "makes too little".
        """);

    private const string Fair = "In the model, the Constructor is short of Iron Ingot: the Smelter makes too little. Build another Smelter beside it.";

    private static readonly Judgement Judged = new(true, false, "Faithful, but no next step.");

    /// <summary>A run whose one answer was graded by older checks that failed it on everything.</summary>
    private static EvalRun GradedByOlderChecks() =>
        EvalRun.Of(
                new DateTimeOffset(2026, 11, 29, 8, 18, 12, TimeSpan.Zero),
                "qwen2.5:7b",
                "the-prompt",
                1,
                [CaseResult.Of("too few producers", "A story.", TooFewSmelters, [
                    new AnswerResult(
                        1,
                        Fair,
                        [6914],
                        ExplanationChecks.All.ToDictionary(check => check, _ => false),
                        ExplanationChecks.All.ToDictionary(check => check, _ => "Failed by an older check."),
                        Judged),
                ], "the-case's-prompt")])
            with { Proposals = ["Prompt: a proposal."] };

    [Fact]
    public void Regrading_a_run_gives_the_current_checks_outcomes_and_the_pass_rates_that_follow()
    {
        EvalRun regraded = GradedByOlderChecks().Regraded(Words);

        AnswerResult answer = Assert.Single(Assert.Single(regraded.Cases).Answers);
        Assert.All(ExplanationChecks.All, check => Assert.True(answer.Checks[check]));
        Assert.Empty(answer.Why);
        Assert.All(ExplanationChecks.All, check => Assert.Equal(1, regraded.PassRates[check]));
        Assert.All(ExplanationChecks.All, check => Assert.Equal(1, regraded.Cases[0].PassRates[check]));
    }

    [Fact]
    public void Regrading_a_run_keeps_everything_but_the_check_outcomes()
    {
        EvalRun before = GradedByOlderChecks();

        EvalRun regraded = before.Regraded(Words);

        Assert.Equal((before.Feature, before.StartedAt, before.Model, before.PromptFingerprint, before.Repeats), (regraded.Feature, regraded.StartedAt, regraded.Model, regraded.PromptFingerprint, regraded.Repeats));
        Assert.Equal(before.Proposals, regraded.Proposals);
        CaseResult result = Assert.Single(regraded.Cases);
        Assert.Equal(("too few producers", "A story.", "the-case's-prompt"), (result.Name, result.Story, result.PromptFingerprint));
        Assert.Equal(TooFewSmelters.GetRawText(), result.Facts.GetRawText());
        AnswerResult answer = Assert.Single(result.Answers);
        Assert.Equal((1, Fair, Judged), (answer.Repeat, answer.Text, answer.Judgement));
        Assert.Equal([6914L], answer.LatencyMilliseconds);
    }
}
