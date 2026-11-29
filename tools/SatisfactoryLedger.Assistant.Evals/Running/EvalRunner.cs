using Microsoft.Extensions.AI;

using SatisfactoryLedger.Assistant.Evals.Cases;
using SatisfactoryLedger.Assistant.Evals.Checks;
using SatisfactoryLedger.Assistant.Evals.Results;
using SatisfactoryLedger.Assistant.Explaining;

namespace SatisfactoryLedger.Assistant.Evals.Running;

/// <summary>
/// A run of the eval set (ADR-0035): each case's facts from the MCP server in memory, explained by the Assistant's own
/// code with the model given, <see cref="RunOptions.Repeats"/> times, each answer graded by the checks, each case with
/// the fingerprint of what its model read.
/// </summary>
internal static class EvalRunner
{
    public static async Task<EvalRun> RunAsync(IReadOnlyList<EvalCase> cases, IChatClient model, string modelName, int repeats, CancellationToken cancellationToken)
    {
        PlainWords words = PlainWords.FromGlossary();
        var timed = new TimedChatClient(model);
        DateTimeOffset started = DateTimeOffset.UtcNow;
        List<CaseResult> results = [];
        foreach (EvalCase evalCase in cases)
        {
            await using CaseTools tools = await CaseTools.StartAsync(evalCase.World(), cancellationToken);
            var explainer = new FindingExplainer(tools.Client);
            List<AnswerResult> answers = [];
            ExplanationResponse? last = null;
            for (int repeat = 1; repeat <= repeats; repeat++)
            {
                last = await explainer.ExplainAsync(evalCase.Request, timed, cancellationToken);
                AnswerResult answer = AnswerResult.Graded(repeat, last.Text, timed.Take(), last.Facts.Answer, words);
                answers.Add(answer);
                Console.WriteLine($"{evalCase.Name} #{repeat}: {string.Join(" ", answer.Checks.Select(outcome => $"{ExplanationChecks.NameOf(outcome.Key)} {(outcome.Value ? "pass" : "FAIL")}"))}");
            }

            // What this case's model read, so the next run can tell whether a change touched it.
            string caseFingerprint = await EvalFingerprint.OfCaseAsync(evalCase, cancellationToken);
            CaseResult result = CaseResult.Of(evalCase.Name, evalCase.Story, last!.Facts.Answer, answers, caseFingerprint);
            if (result.Flaky.Count > 0)
            {
                Console.WriteLine($"{evalCase.Name} is flaky: {string.Join(", ", result.Flaky.Select(ExplanationChecks.NameOf))}.");
            }

            results.Add(result);
        }

        // Of every case, also for a trial of one: what the guardrail compares with.
        string fingerprint = await EvalFingerprint.OfAsync(EvalCases.All, cancellationToken);
        return EvalRun.Of(started, modelName, fingerprint, repeats, results);
    }
}
