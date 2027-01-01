using RentFlow.Application.Modules.Settings.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace RentFlow.Application.Modules.Settings.Commands.UpdatePreferences
{
    public sealed class UpdatePreferencesCommandHandler(IAppDbContext ctx, IAppCurrentUser currentUser, ICurrencyConverter converter)
    : IRequestHandler<UpdatePreferencesCommand, PreferencesDto>
    {
        public async Task<PreferencesDto> Handle(UpdatePreferencesCommand command, CancellationToken ct)
        {
            var userId = currentUser.UserId ?? throw new UnauthorizedException("Korisnik nije prijavljen.");

            if (command.PreferredCurrencyId is { } currencyId)
                await converter.EnsureSupportedAsync(currencyId, "preferredCurrencyId", ct);

            var settings = await ctx.UserSettingsEntity.FirstOrDefaultAsync(s => s.UserId == userId && !s.IsDeleted, ct);
            var isNew = settings is null;

            if (settings is null)
            {
                settings = new UserSettingsEntity { UserId = userId };
                ctx.UserSettingsEntity.Add(settings);
            }

            settings.PreferredCurrencyId = command.PreferredCurrencyId;
            settings.ListView = command.ListView;

            try
            {
                await ctx.SaveChangesCheckedAsync(ct);
            }
            catch (DbUpdateException) when (isNew)
            {
                throw Problems.Conflict("Postavke se upravo čuvaju. Pokušajte ponovo.");
            }

            return new PreferencesDto { PreferredCurrencyId = settings.PreferredCurrencyId, ListView = settings.ListView };
        }
    }
}
