using RentFlow.Application.Modules.Transactions.Common;

namespace RentFlow.Application.Modules.Transactions.Queries.GetPaymentQuote;

public sealed class GetPaymentQuoteQueryHandler(IAppDbContext ctx, IAppCurrentUser currentUser, TimeProvider time)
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
        var quote = await ctx.QuoteAsync(query.Amount, contract.CurrencyId, query.PaidCurrencyId ?? contract.CurrencyId, date, ct);

        return new PaymentQuoteDto
        {
            OriginalAmount = quote.OriginalAmount,
            OriginalCurrencyCode = quote.OriginalCurrencyCode,
            PaidAmount = quote.PaidAmount,
            PaidCurrencyCode = quote.PaidCurrencyCode,
            AppliedRate = quote.AppliedRate,
            SameCurrency = quote.SameCurrency,
            RateValidFromUtc = quote.RateValidFromUtc
        };
    }
}