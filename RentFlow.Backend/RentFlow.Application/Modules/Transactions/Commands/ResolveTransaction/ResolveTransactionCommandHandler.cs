using RentFlow.Application.Modules.Transactions.Common;
using RentFlow.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace RentFlow.Application.Modules.Transactions.Commands.ResolveTransaction
{
    public sealed class ResolveTransactionCommandHandler(IAppDbContext ctx, IAppCurrentUser currentUser, TimeProvider time)
    : IRequestHandler<ResolveTransactionCommand, ResolveTransactionCommandDto>
    {
        public async Task<ResolveTransactionCommandDto> Handle(ResolveTransactionCommand cmd, CancellationToken ct)
        {
            var userId = currentUser.UserId;

            var transaction = await ctx.Transactions
                .Include(t => t.Contract)
                .Include(t => t.Installment)
                .FirstOrDefaultAsync(t => t.Id == cmd.TransactionId && !t.IsDeleted, ct);

            var contract = transaction?.Contract;
            var isReceiver = contract is not null && contract.BuyerOrTenantId != userId
                             && (contract.SellerOrLandlordId == userId || currentUser.IsAdmin);
            if (transaction is null || contract is null || !isReceiver) throw Problems.NotFound("Uplata nije pronađena.");

            var next = TransactionStatusRules.Apply(transaction.Status, cmd.Action)
                ?? throw Problems.Invalid("status", "Mijenjati se mogu samo uplate na čekanju.");

            var now = time.GetUtcNow().UtcDateTime;

            if (cmd.Action == TransactionAction.Confirm)
            {
                if (!PaymentReview.Matches(cmd.ExpectedPaidAmount, cmd.ExpectedPaidCurrencyId, transaction.PaidAmount, transaction.PaidCurrencyId))
                    throw Problems.Conflict("Iznos ili valuta uplate je u međuvremenu promijenjen. Pregledajte uplatu ponovo prije potvrde.");

                var denied = TransactionRules.CanRecord(transaction.Purpose, contract.ContractType, contract.Status);
                if (denied is not null) throw Problems.Invalid("status", denied + " Uplatu možete odbiti.");

                if (transaction.Installment is { Status: InstallmentStatus.Cancelled })
                    throw Problems.Invalid("status", "Rata je otkazana raskidom ugovora. Uplatu možete odbiti.");
            }

            transaction.Status = next;
            transaction.ResolvedById = userId;
            transaction.ResolutionNote = cmd.Note.TrimToNull();

            if (cmd.Action == TransactionAction.Confirm)
            {
                transaction.ExecutedAtUtc = now;
                if (transaction.Installment is not null)
                    await ctx.MarkPaidIfCoveredAsync(transaction.Installment, transaction.OriginalAmount, ct);
            }

            contract.ModifiedAtUtc = now;   
            await ctx.SaveChangesCheckedAsync(ct);

            return new ResolveTransactionCommandDto
            {
                Status = transaction.Status,
                InstallmentStatus = transaction.Installment?.Status,
                ExecutedAtUtc = transaction.ExecutedAtUtc
            };
        }
    }
}
