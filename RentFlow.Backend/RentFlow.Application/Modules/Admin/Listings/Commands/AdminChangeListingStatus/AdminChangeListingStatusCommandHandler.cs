using RentFlow.Application.Modules.Listings.Commands.ChangeListingStatus;
using System;
using System.Collections.Generic;
using System.Text;

namespace RentFlow.Application.Modules.Admin.Listings.Commands.AdminChangeListingStatus
{
    public sealed class AdminChangeListingStatusCommandHandler(IAppDbContext ctx, IAppCurrentUser currentUser, ISender sender)
    : IRequestHandler<AdminChangeListingStatusCommand, AdminListingActionDto>
    {
        public async Task<AdminListingActionDto> Handle(AdminChangeListingStatusCommand command, CancellationToken ct)
        {
            if (!currentUser.IsAdmin) throw Problems.NotFound("Stranica nije pronađena.");

            if (!await ctx.Listings.AnyAsync(l => l.Id == command.ListingId && !l.IsDeleted, ct))
                throw Problems.NotFound("Oglas nije pronađen.");

            await sender.Send(new ChangeListingStatusCommand(command.ListingId, command.Action), ct);

            var status = await ctx.Listings.AsNoTracking()
                .Where(l => l.Id == command.ListingId)
                .Select(l => l.Status)
                .FirstAsync(ct);

            return new AdminListingActionDto { Status = status };
        }
    }
}
