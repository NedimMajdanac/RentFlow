using RentFlow.Application.Modules.Requests.Commands.ChangeRequestStatus;
using System;
using System.Collections.Generic;
using System.Text;

namespace RentFlow.Application.Modules.Admin.Requests.Commands.AdminChangeRequestStatus
{
    public sealed class AdminChangeRequestStatusCommandHandler(IAppDbContext ctx, IAppCurrentUser currentUser, ISender sender)
    : IRequestHandler<AdminChangeRequestStatusCommand, ChangeRequestStatusCommandDto>
    {
        public async Task<ChangeRequestStatusCommandDto> Handle(AdminChangeRequestStatusCommand command, CancellationToken ct)
        {
            if (!currentUser.IsAdmin) throw Problems.NotFound("Stranica nije pronađena.");

            if (!await ctx.Requests.AnyAsync(r => r.Id == command.RequestId && !r.IsDeleted, ct))
                throw Problems.NotFound("Zahtjev nije pronađen.");

            return await sender.Send(new ChangeRequestStatusCommand(command.RequestId, command.Action, command.Note), ct);
        }
    }
}
