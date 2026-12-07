using SatisfactoryLedger.SharedKernel;

namespace SatisfactoryLedger.Catalog.Browsing.Dto.Responses;

internal sealed record RateResponse(decimal PerMinute, string Exact)
{
    public static RateResponse From(Rate rate) => new(rate.ToDecimal(), rate.ToExactString());
}