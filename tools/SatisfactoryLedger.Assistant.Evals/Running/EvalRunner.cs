using Microsoft.Extensions.AI;

using SatisfactoryLedger.Assistant.Evals.Cases;
using SatisfactoryLedger.Assistant.Evals.Checks;
using SatisfactoryLedger.Assistant.Evals.Results;
using SatisfactoryLedger.Assistant.Explaining;

namespace SatisfactoryLedger.Assistant.Evals.Running;

/// <summary>
/// A run of the eval set (ADR-0035): each case's facts from the MCP server in memory, explained by the Assistant's own
/// code with the model given, <see cref="RunOptions.Repeats"/> times, each answer graded by the checks.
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
                IReadOnlyList<CheckOutcome> outcomes = ExplanationChecks.Grade(last.Text, last.Facts.Answer, words);
                answers.Add(new AnswerResult(
                    repeat,
                    last.Text,
                    timed.Take(),
                    outcomes.ToDictionary(outcome => outcome.Check, outcome => outcome.Passed, StringComparer.Ordinal),
                    outcomes.Where(outcome => outcome.Why is not null).ToDictionary(outcome => outcome.Check, outcome => outcome.Why!, StringComparer.Ordinal)));
                Console.WriteLine($"{evalCase.Name} #{repeat}: {string.Join(" ", outcomes.Select(outcome => $"{outcome.Check} {(outcome.Passed ? "pass" : "FAIL")}"))}");
            }

            results.Add(new CaseResult(evalCase.Name, evalCase.Story, last!.Facts.Answer, answers));
        }

        return new EvalRun(
            EvalResults.ExplainAFinding, started, modelName, ExplanationPrompt.Fingerprint, repeats, results, EvalRun.RatesOf(results, ExplanationChecks.All));
    }
}
