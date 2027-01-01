using RentFlow.Application.Modules.Settings.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace RentFlow.Application.Modules.Settings.Queries.GetPreferences
{
    public sealed class GetPreferencesQueryHandler(IAppDbContext ctx, IAppCurrentUser currentUser, ICurrencyConverter converter)
    : IRequestHandler<GetPreferencesQuery, PreferencesDto>
    {
        public async Task<PreferencesDto> Handle(GetPreferencesQuery request, CancellationToken ct)
        {
            var userId = currentUser.UserId;

            var settings = await ctx.UserSettingsEntity.AsNoTracking()
                .FirstOrDefaultAsync(s => s.UserId == userId && !s.IsDeleted, ct);
            var supported = await converter.GetSupportedAsync(ct);

            return PreferenceMapper.ToDto(settings, supported.Select(c => c.Id).ToList());
        }
    }
}
