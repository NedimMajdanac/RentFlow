using RentFlow.Application.Modules.Refunds.Common;
using RentFlow.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace RentFlow.Application.Modules.Refunds.Queries.GetTransactionRefunds
{
    public sealed class GetTransactionRefundsQueryHandler(IAppDbContext ctx, IAppCurrentUser currentUser)
    : IRequestHandler<GetTransactionRefundsQuery, TransactionRefundsDto>
    {
        public async Task<TransactionRefundsDto> Handle(GetTransactionRefundsQuery query, CancellationToken ct)
        {
            var userId = currentUser.UserId
                ?? throw new UnauthorizedAccessException("A signed-in user is required.");

            var isAdmin = currentUser.IsAdmin;

            var payment = await ctx.Transactions.AsNoTracking()
                .Where(t => t.Id == query.TransactionId && !t.IsDeleted
                         && (t.Contract.SellerOrLandlordId == userId || t.Contract.BuyerOrTenantId == userId || isAdmin))
                .Select(t => new
                {
                    t.Id,
                    t.ContractId,
                    t.Status,
                    t.PaidAmount,
                    PaidCode = t.PaidCurrency.Code,
                    t.Contract.ContractType,
                    ContractStatus = t.Contract.Status,
                    t.Contract.SellerOrLandlordId,
                    t.Contract.BuyerOrTenantId
                })
                .FirstOrDefaultAsync(ct)
                ?? throw Problems.NotFound("Uplata nije pronađena.");

            var refunds = await ctx.Refunds.AsNoTracking()
                .Where(r => r.TransactionId == payment.Id && !r.IsDeleted)
                .OrderByDescending(r => r.RefundDate).ThenByDescending(r => r.Id)
                .Select(RefundProjections.Item(userId, isAdmin))
                .ToListAsync(ct);

            var refunded = refunds.Where(r => r.Status == RefundStatus.Completed).Sum(r => r.TransactionAmount);
            var pending = refunds.Where(r => r.Status == RefundStatus.Pending).Sum(r => r.TransactionAmount);

            var denied = RefundRules.CanRefund(payment.Status, payment.ContractType, payment.ContractStatus);
            var refundable = denied is null ? Math.Max(0m, payment.PaidAmount - refunded - pending) : 0m;
            var isReceiver = payment.BuyerOrTenantId != userId && (payment.SellerOrLandlordId == userId || isAdmin);

            string? reason = denied;
            if (denied is null && refundable <= 0) reason = "Uplata je već u potpunosti vraćena (ili je ostatak rezervisan povratom na čekanju).";

            return new TransactionRefundsDto
            {
                TransactionId = payment.Id,
                ContractId = payment.ContractId,
                PaymentStatus = payment.Status,
                PaymentAmount = payment.PaidAmount,
                PaymentCurrencyCode = payment.PaidCode,
                Refunded = refunded,
                Pending = pending,
                Refundable = refundable,
                CanRefund = isReceiver && reason is null,
                CannotRefundReason = reason,
                Refunds = refunds
            };
        }
    }
}
