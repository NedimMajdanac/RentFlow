using RentFlow.Application.Modules.Transactions.Common;

namespace RentFlow.Application.Modules.Transactions.Queries.GetPaymentQuote;

public sealed class GetPaymentQuoteQueryHandler(
    IAppDbContext ctx, IAppCurrentUser currentUser, ICurrencyConverter converter, TimeProvider time)
    : IRequestHandler<GetPaymentQuoteQuery, PaymentQuoteDto>
{
    public async Task<PaymentQuoteDto> Handle(GetPaymentQuoteQuery query, CancellationToken ct)
    {
        var userId = currentUser.UserId;

        var contract = await ctx.Contracts.AsNoTracking()
            .Where(c => c.Id == query.ContractId && !c.IsDeleted
                     && (c.SellerOrLandlordId == userId || c.BuyerOrTenantId == userId || currentUser.IsAdmin))
            .Select(c => new { c.CurrencyId })
            .FirstOrDefaultAsync(ct)
            ?? throw Problems.NotFound("Ugovor nije pronađen.");

        var date = query.PaymentDate ?? DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var q = await converter.ConvertAsync(query.Amount, contract.CurrencyId, query.PaidCurrencyId ?? contract.CurrencyId, date, ct);

        var snapshot = ConversionSnapshot.From(q, date);


        return new PaymentQuoteDto
        {
            OriginalAmount = q.FromAmount,
            OriginalCurrencyCode = q.FromCode,
            PaidAmount = q.ToAmount,
            PaidCurrencyCode = q.ToCode,
            AppliedRate = q.Rate,
            SameCurrency = q.SameCurrency,
            RateValidFromUtc = q.RateValidFromUtc,
            BaseCurrencyCode = q.BaseCode,
            OriginalRateToBase = q.FromRateToBase,
            PaidRateToBase = q.ToRateToBase,
            Steps = ConversionExplainer.Steps(snapshot)
        };
    }
}