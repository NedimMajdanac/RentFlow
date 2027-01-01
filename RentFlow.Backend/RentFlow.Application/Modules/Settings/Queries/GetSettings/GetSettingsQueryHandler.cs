using RentFlow.Application.Modules.Currencies.Common;
using RentFlow.Application.Modules.Settings.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace RentFlow.Application.Modules.Settings.Queries.GetSettings
{
    public sealed class GetSettingsQueryHandler(
    IAppDbContext ctx, IAppCurrentUser currentUser, ICurrencyConverter converter, TimeProvider time)
    : IRequestHandler<GetSettingsQuery, SettingsDto>
    {
        public async Task<SettingsDto> Handle(GetSettingsQuery request, CancellationToken ct)
        {
            var userId = currentUser.UserId;

            var user = await ctx.Users.AsNoTracking()  
                .Where(u => u.Id == userId && !u.IsDeleted)
                .Select(u => new { u.Id, u.Firstname, u.Lastname, u.Email, u.IsAdmin, u.IsVerified, u.CreatedAtUtc })
                .FirstOrDefaultAsync(ct)
                ?? throw Problems.NotFound("Korisnik nije pronađen.");

            var settings = await ctx.UserSettingsEntity.AsNoTracking()
                .FirstOrDefaultAsync(s => s.UserId == userId && !s.IsDeleted, ct);

            var supported = await converter.GetSupportedAsync(ct);
            var baseCurrency = supported.FirstOrDefault(c => c.IsBase);
            var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);

            var currencies = new List<AppCurrencyDto>();
            foreach (var c in supported) currencies.Add(await DescribeAsync(c, baseCurrency, today, ct));

            return new SettingsDto
            {
                Account = new AccountDto
                {
                    Id = user.Id,
                    FullName = $"{user.Firstname} {user.Lastname}".Trim(),
                    Email = user.Email,
                    IsAdmin = user.IsAdmin,
                    IsVerified = user.IsVerified,
                    MemberSinceUtc = user.CreatedAtUtc
                },
                Preferences = PreferenceMapper.ToDto(settings, supported.Select(c => c.Id).ToList()),
                Application = new ApplicationInfoDto
                {
                    BaseCurrencyCode = baseCurrency?.Code ?? "BAM",
                    AmountDecimals = CurrencyRules.AmountDecimals,
                    Currencies = currencies
                }
            };
        }

        private async Task<AppCurrencyDto> DescribeAsync(SupportedCurrency c, SupportedCurrency? baseCurrency, DateOnly today, CancellationToken ct)
        {
            AppCurrencyDto Make(decimal? rate, DateTime? validFrom) => new()
            {
                Id = c.Id,
                Code = c.Code,
                Name = c.Name,
                IsBase = c.IsBase,
                RateToBase = rate,
                RateValidFromUtc = validFrom
            };

            if (c.IsBase) return Make(1m, null);
            if (baseCurrency is null) return Make(null, null);

            try
            {
                var q = await converter.ConvertAsync(1m, c.Id, baseCurrency.Id, today, ct);
                return Make(q.Rate, q.RateValidFromUtc);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                return Make(null, null);
            }
        }
    }
}
