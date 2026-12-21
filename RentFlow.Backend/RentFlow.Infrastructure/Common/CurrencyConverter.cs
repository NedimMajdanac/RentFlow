using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Contracts.Documents;
using RentFlow.Application.Modules.Currencies.Common;
using RentFlow.Application.Modules.Transactions.Common;
using RentFlow.Shared.Options;

namespace RentFlow.Infrastructure.Common;

/// <summary>
/// Converts between the supported currencies using the starter's exchange rate list (rate to KM, with history).
/// STARTER DEPENDENCIES (the only ones in the application): CurrencyEntity.Id/Code/Name and
/// ExchangeRateEntity.Id/CurrencyId/RateToBam/ValidFrom. If the starter names them differently, change them here.
/// </summary>
public sealed class CurrencyConverter(IAppDbContext ctx, IOptions<CurrencyOptions> options) : ICurrencyConverter
{
    private readonly CurrencyOptions _options = options.Value;

    private sealed record Currency(int Id, string Code);
    private sealed record RateRow(int Id, DateTime ValidFrom);
    private string Base => _options.BaseCurrency.ToUpperInvariant();

    public async Task<IReadOnlyList<SupportedCurrency>> GetSupportedAsync(CancellationToken ct)
    {
        var supported = _options.Supported;

        var rows = await ctx.Currencies.AsNoTracking()
            .Where(c => supported.Contains(c.Code))               
            .OrderBy(c => c.Code)
            .Select(c => new { c.Id, c.Code, c.Name })            
            .ToListAsync(ct);

        return rows
            .Select(r => new SupportedCurrency(r.Id, r.Code, r.Name,
                string.Equals(r.Code, _options.BaseCurrency, StringComparison.OrdinalIgnoreCase)))
            .ToList();
    }

    public async Task EnsureSupportedAsync(int currencyId, string field, CancellationToken ct)
        => _ = await LoadSupportedAsync(currencyId, field, ct);

    public async Task<ConversionResult> ConvertAsync(
        decimal amount, int fromCurrencyId, int toCurrencyId, DateOnly date, CancellationToken ct,
        string fromField = "currencyId", string toField = "paidCurrencyId")
    {
        if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount), "The amount must not be negative.");

        var from = await LoadSupportedAsync(fromCurrencyId, fromField, ct);
        var to = fromCurrencyId == toCurrencyId ? from : await LoadSupportedAsync(toCurrencyId, toField, ct);

        if (from.Id == to.Id)
            return new ConversionResult(
                from.Id, from.Code, amount, 1m, to.Id, to.Code, amount, 1m, 1m, Base, null, null, CurrencyRules.RuleVersion);

        var fromRate = await RateToBaseAsync(from, date, fromField, ct);
        var toRate = await RateToBaseAsync(to, date, toField, ct);

        var converted = MoneyMath.Convert(amount, fromRate.Rate, toRate.Rate);
        if (amount > 0 && converted <= 0)
            throw Problems.Invalid("amount", "Iznos je premalen za preračun u odabranu valutu.");

        var used = fromRate.Row ?? toRate.Row;

        return new ConversionResult(
            from.Id, from.Code, amount, fromRate.Rate,
            to.Id, to.Code, converted, toRate.Rate,
            MoneyMath.CrossRate(fromRate.Rate, toRate.Rate), Base, used?.Id, used?.ValidFrom, CurrencyRules.RuleVersion);
    }

    private async Task<Currency> LoadSupportedAsync(int id, string field, CancellationToken ct)
    {
        var row = await ctx.Currencies.AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new { c.Id, c.Code })                     
            .FirstOrDefaultAsync(ct);

        if (row is null) throw Problems.Invalid(field, "Odabrana valuta ne postoji.");

        if (!CurrencyRules.IsSupported(row.Code, _options.Supported))
            throw Problems.Invalid(field,
                $"Valuta {row.Code} nije podržana. Podržane valute: {string.Join(", ", _options.Supported)}.");

        return new Currency(row.Id, row.Code);
    }

    /// <summary>
    /// The rate that applied at the end of the given day: the latest row whose ValidFrom is before the next day.
    /// Older rows are the rate history and are never deleted. No rate for that day is an error, never a guess.
    /// </summary>
    private async Task<(decimal Rate, RateRow? Row)> RateToBaseAsync(Currency currency, DateOnly date, string field, CancellationToken ct)
    {
        if (string.Equals(currency.Code, _options.BaseCurrency, StringComparison.OrdinalIgnoreCase)) return (1m, null);

        var cutoff = CurrencyRules.RateCutoff(date);
        var currencyId = currency.Id;

        var row = await ctx.ExchangeRates.AsNoTracking()
            .Where(r => r.CurrencyId == currencyId && r.ValidFromUtc < cutoff)      
            .OrderByDescending(r => r.ValidFromUtc).ThenByDescending(r => r.Id)     
            .Select(r => new { r.Id, r.ValidFromUtc, Rate = r.RateToBase })          
            .FirstOrDefaultAsync(ct);

        if (row is null || row.Rate <= 0)
            throw Problems.Invalid(field, $"Za valutu {currency.Code} nema kursa na dan {ContractTexts.Date(date)}.");

        return (row.Rate, new RateRow(row.Id, row.ValidFromUtc));
    }
}