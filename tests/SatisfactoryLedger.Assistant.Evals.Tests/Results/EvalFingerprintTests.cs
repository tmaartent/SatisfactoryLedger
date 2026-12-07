using SatisfactoryLedger.Assistant.Evals.Cases;
using SatisfactoryLedger.Assistant.Evals.Results;

namespace SatisfactoryLedger.Assistant.Evals.Tests.Results;

public class EvalFingerprintTests
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private static readonly EvalCase TooFewProducers = EvalCases.Named("too few producers");

    [Fact]
    public async Task The_same_cases_give_the_same_fingerprint()
    {
        Assert.Equal(await EvalFingerprint.OfAsync([TooFewProducers], Cancellation), await EvalFingerprint.OfAsync([TooFewProducers], Cancellation));
    }

    [Fact]
    public async Task Another_trace_for_a_case_gives_another_fingerprint_though_the_rules_are_the_same()
    {
        EvalCase otherTrace = TooFewProducers with { World = EvalCases.Named("bottleneck").World };

        Assert.NotEqual(await EvalFingerprint.OfAsync([TooFewProducers], Cancellation), await EvalFingerprint.OfAsync([otherTrace], Cancellation));
    }

    [Fact]
    public async Task Another_finding_asked_about_gives_another_fingerprint()
    {
        EvalCase rods = EvalCases.Named("too few consumers");

        Assert.NotEqual(await EvalFingerprint.OfAsync([TooFewProducers], Cancellation), await EvalFingerprint.OfAsync([TooFewProducers, rods], Cancellation));
    }

    [Fact]
    public async Task A_case_s_own_fingerprint_is_of_what_its_model_reads_alone_not_of_the_run()
    {
        EvalCase rods = EvalCases.Named("too few consumers");

        string producers = await EvalFingerprint.OfCaseAsync(TooFewProducers, Cancellation);

        Assert.NotEqual(await EvalFingerprint.OfCaseAsync(rods, Cancellation), producers);
        Assert.NotEqual(await EvalFingerprint.OfAsync([TooFewProducers, rods], Cancellation), producers);
    }
}
