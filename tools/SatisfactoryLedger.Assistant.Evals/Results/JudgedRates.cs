namespace SatisfactoryLedger.Assistant.Evals.Results;

internal sealed record JudgedRates(JudgedRate Faithful, JudgedRate NextStepFollows)
{
    public bool Keeps => Faithful.Rose && !NextStepFollows.Fell;

    public static JudgedRates? Of(IReadOnlyList<AnswerResult> before, IReadOnlyList<AnswerResult> after) =>
        !AllJudged(before) || !AllJudged(after)
            ? null
            : new JudgedRates(
                new JudgedRate(RateOf(before, judgement => judgement.Faithful), RateOf(after, judgement => judgement.Faithful)),
                new JudgedRate(RateOf(before, judgement => judgement.NextStepFollows), RateOf(after, judgement => judgement.NextStepFollows)));

    public static bool AllJudged(IReadOnlyList<AnswerResult> answers) => answers.Count > 0 && answers.All(answer => answer.Judgement is not null);

    private static double RateOf(IReadOnlyList<AnswerResult> answers, Func<Judgement, bool> holds) =>
        answers.Count == 0 ? 0 : (double)answers.Count(answer => holds(answer.Judgement!)) / answers.Count;
}
