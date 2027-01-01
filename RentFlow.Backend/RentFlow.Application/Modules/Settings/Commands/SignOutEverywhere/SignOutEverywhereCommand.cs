using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;

namespace RentFlow.Application.Modules.Settings.Commands.SignOutEverywhere;

public sealed record SignOutEverywhereCommand : IRequest;

public sealed class SignOutEverywhereCommandHandler(IAppDbContext ctx, IAppCurrentUser currentUser)
    : IRequestHandler<SignOutEverywhereCommand>
{
    public async Task Handle(SignOutEverywhereCommand command, CancellationToken ct)
    {
        var user = await ctx.Users.FirstOrDefaultAsync(u => u.Id == currentUser.UserId && !u.IsDeleted, ct)   
            ?? throw Problems.NotFound("Korisnik nije pronađen.");

        user.RevokeTokens();
        await ctx.SaveChangesCheckedAsync(ct);
    }
}