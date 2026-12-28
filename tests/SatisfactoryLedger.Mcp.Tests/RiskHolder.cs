namespace SatisfactoryLedger.Mcp.Tests;

internal sealed record RiskHolder(object[] Risks, Func<int[], object> AnswerPointingAt)
{
    public static (object[] Holders, object[] Risks) Answered(RiskHolder[] holders)
    {
        object[] risks = [.. holders.SelectMany(holder => holder.Risks).Distinct(ReferenceEqualityComparer.Instance).OfType<object>()];
        return ([.. holders.Select(holder => holder.AnswerPointingAt([.. holder.Risks.Select(risk => Array.IndexOf(risks, risk))]))], risks);
    }
}
