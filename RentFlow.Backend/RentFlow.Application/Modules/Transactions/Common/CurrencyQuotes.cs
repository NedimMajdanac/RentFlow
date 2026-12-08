using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Contracts.Documents;

namespace RentFlow.Application.Modules.Transactions.Common;

public sealed record PaymentQuote(
    int OriginalCurrencyId, string OriginalCurrencyCode, decimal OriginalAmount,
    int PaidCurrencyId, string PaidCurrencyCode, decimal PaidAmount,
    decimal AppliedRate, int? ExchangeRateId, DateTime? RateValidFromUtc)
{
    public bool SameCurrency => OriginalCurrencyId == PaidCurrencyId;
}

public static class CurrencyQuotes
{
    private const string BaseCurrency = "BAM";

    /// <summary>
    /// Converts an amount from the contract currency to the currency it is paid in, using the rate that was valid
    /// on the payment date (the exchange rates keep their history). The same currency needs no rate.
    /// </summary>
    public static async Task<PaymentQuote> QuoteAsync(
        this IAppDbContext ctx, decimal amount, int originalCurrencyId, int paidCurrencyId, DateOnly date, CancellationToken ct)
    {
        var ids = new[] { originalCurrencyId, paidCurrencyId }.Distinct().ToList();
        var currencies = await ctx.Currencies.AsNoTracking()
            .Where(c => ids.Contains(c.Id))
            .Select(c => new { c.Id, c.Code })   
            .ToListAsync(ct);

        var original = currencies.FirstOrDefault(c => c.Id == originalCurrencyId)
            ?? throw Problems.Invalid("currencyId", "Valuta ugovora ne postoji.");
        var paid = currencies.FirstOrDefault(c => c.Id == paidCurrencyId)
            ?? throw Problems.Invalid("paidCurrencyId", "Odabrana valuta ne postoji.");

        if (original.Id == paid.Id)
            return new PaymentQuote(original.Id, original.Code, amount, paid.Id, paid.Code, amount, 1m, null, null);

        var from = await RateToBamAsync(ctx, original.Id, original.Code, date, "currencyId", ct);
        var to = await RateToBamAsync(ctx, paid.Id, paid.Code, date, "paidCurrencyId", ct);

        var used = from.Row ?? to.Row;

        return new PaymentQuote(
            original.Id, original.Code, amount,
            paid.Id, paid.Code, MoneyMath.Convert(amount, from.Rate, to.Rate),
            MoneyMath.CrossRate(from.Rate, to.Rate), used?.Id, used?.ValidFrom);
    }

    private sealed record RateRow(int Id, DateTime ValidFrom);

    private static async Task<(decimal Rate, RateRow? Row)> RateToBamAsync(
        IAppDbContext ctx, int currencyId, string code, DateOnly date, string field, CancellationToken ct)
    {
        if (code == BaseCurrency) return (1m, null);

        var cutoff = date.AddDays(1).ToDateTime(TimeOnly.MinValue);

        var row = await ctx.ExchangeRates.AsNoTracking()
            .Where(r => r.CurrencyId == currencyId && r.ValidFromUtc < cutoff)   
            .OrderByDescending(r => r.ValidFromUtc)
            .Select(r => new { r.Id, r.ValidFromUtc, Rate = r.RateToBase })       
            .FirstOrDefaultAsync(ct);

        if (row is null || row.Rate <= 0)
            throw Problems.Invalid(field, $"Za valutu {code} nema kursa na dan {ContractTexts.Date(date)}.");

        return (row.Rate, new RateRow(row.Id, row.ValidFromUtc));
    }
}