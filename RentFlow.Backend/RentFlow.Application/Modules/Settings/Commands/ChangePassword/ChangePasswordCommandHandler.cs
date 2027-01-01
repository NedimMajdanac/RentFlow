using System;
using System.Collections.Generic;
using System.Text;

namespace RentFlow.Application.Modules.Settings.Commands.ChangePassword
{
    public sealed class ChangePasswordCommandHandler(IAppDbContext ctx, IAppCurrentUser currentUser, IUserPasswordService passwords)
    : IRequestHandler<ChangePasswordCommand>
    {
        public async Task Handle(ChangePasswordCommand command, CancellationToken ct)
        {
            var user = await ctx.Users.FirstOrDefaultAsync(u => u.Id == currentUser.UserId && !u.IsDeleted, ct)   
                ?? throw Problems.NotFound("Korisnik nije pronađen.");

            if (!passwords.Verify(user.PasswordHash, command.CurrentPassword))
                throw Problems.Invalid("currentPassword", "Trenutna lozinka nije ispravna.");

            user.PasswordHash = passwords.Hash(command.NewPassword);

            user.RevokeTokens();

            await ctx.SaveChangesCheckedAsync(ct);
        }
    }
}
