using RentFlow.Application.Modules.Refunds.Common;
using RentFlow.Application.Modules.Transactions.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace RentFlow.Application.Modules.Refunds.Commands.ResolveRefund
{
    public sealed class ResolveRefundCommandHandler(IAppDbContext ctx, IAppCurrentUser currentUser, TimeProvider time)
    : IRequestHandler<ResolveRefundCommand, ResolveRefundCommandDto>
    {
        public async Task<ResolveRefundCommandDto> Handle(ResolveRefundCommand cmd, CancellationToken ct)
        {
            var userId = currentUser.UserId;

            var refund = await ctx.Refunds
                .Include(r => r.Transaction).ThenInclude(t => t.Contract)
                .Include(r => r.Transaction).ThenInclude(t => t.Installment)
                .FirstOrDefaultAsync(r => r.Id == cmd.RefundId && !r.IsDeleted, ct);

            var payment = refund?.Transaction;
            var contract = payment?.Contract;
            var isReceiver = contract is not null && contract.BuyerOrTenantId != userId
                             && (contract.SellerOrLandlordId == userId || currentUser.IsAdmin);
            if (refund is null || payment is null || contract is null || !isReceiver)
                throw Problems.NotFound("Povrat nije pronađen.");

            var next = RefundStatusRules.Apply(refund.Status, cmd.Action)
                ?? throw Problems.Invalid("status", "Mijenjati se mogu samo povrati na čekanju.");

            var now = time.GetUtcNow().UtcDateTime;

            if (cmd.Action == TransactionAction.Confirm)
            {
                var denied = RefundRules.CanRefund(payment.Status, contract.ContractType, contract.Status);
                if (denied is not null) throw Problems.Invalid("status", denied + " Povrat možete odbiti.");

                refund.ExecutedAtUtc = now;
                if (payment.Installment is not null)
                    await ctx.SyncInstallmentStatusAsync(payment.Installment, 0m, refund.ContractAmount, ct);
            }

            refund.Status = next;
            refund.ResolvedById = userId;
            refund.ResolutionNote = cmd.Note.TrimToNull();

            contract.ModifiedAtUtc = now;   
            await ctx.SaveChangesCheckedAsync(ct);

            return new ResolveRefundCommandDto
            {
                Status = refund.Status,
                InstallmentStatus = payment.Installment?.Status,
                ExecutedAtUtc = refund.ExecutedAtUtc
            };
        }
    }
}
