using FluentValidation.Results;
using RentFlow.Application.Modules.Contracts.Common;
using RentFlow.Application.Modules.Properties.Common;
using RentFlow.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace RentFlow.Application.Modules.Contracts.Commands.UpdateContract
{
    public sealed class UpdateContractCommandHandler(IAppDbContext ctx, IAppCurrentUser currentUser, TimeProvider time)
    : IRequestHandler<UpdateContractCommand>
    {
        public async Task Handle(UpdateContractCommand command, CancellationToken ct)
        {
            var contract = await ctx.Contracts
                .Include(c => c.Request).ThenInclude(r => r.Listing)
                .FirstOrDefaultAsync(c => c.Id == command.Id && !c.IsDeleted, ct);

            if (contract is null || (contract.SellerOrLandlordId != currentUser.UserId && !currentUser.IsAdmin))
                throw Problems.NotFound("Ugovor nije pronađen.");

            if (contract.Status != ContractStatus.Draft)
                throw Problems.Invalid("status", "Mijenjati se mogu samo ugovori u pripremi.");

            var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
            var problems = ContractTermsRules.Validate(command.StartDate, command.EndDate, command.Amount, command.Deposit, today);
            if (problems.Count > 0)
                throw new ValidationException(problems.Select(p => new ValidationFailure(p.Field, p.Message)));

            if (!await ctx.Currencies.AnyAsync(c => c.Id == command.CurrencyId, ct))
                throw Problems.Invalid("currencyId", "Odabrana valuta ne postoji.");

            var conflict = await ctx.FindContractConflictAsync(
                contract.Request.Listing.PropertyId, ContractType.Rent, command.StartDate, command.EndDate, contract.Id, ct);
            if (conflict is not null) throw Problems.Conflict(conflict);

            contract.StartDate = command.StartDate;
            contract.EndDate = command.EndDate;
            contract.Amount = command.Amount;
            contract.CurrencyId = command.CurrencyId;
            contract.Deposit = command.Deposit;

            await ctx.SaveChangesCheckedAsync(ct);
        }
    }
}
