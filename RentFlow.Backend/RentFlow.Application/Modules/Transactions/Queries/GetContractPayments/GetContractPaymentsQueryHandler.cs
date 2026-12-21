using RentFlow.Application.Modules.Contracts.Documents;
using RentFlow.Application.Modules.Transactions.Common;
using RentFlow.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace RentFlow.Application.Modules.Transactions.Queries.GetContractPayments
{
    public sealed class GetContractPaymentsQueryHandler(IAppDbContext ctx, IAppCurrentUser currentUser, TimeProvider time)
    : IRequestHandler<GetContractPaymentsQuery, ContractPaymentsDto>
    {
        private const int MaxHistoryItems = 1000;

        public async Task<ContractPaymentsDto> Handle(GetContractPaymentsQuery query, CancellationToken ct)
        {
            var userId = currentUser.UserId
                ?? throw new UnauthorizedAccessException("An authenticated user is required.");
            var isAdmin = currentUser.IsAdmin;
            var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);

            var contract = await ctx.Contracts.AsNoTracking()
                .Where(c => c.Id == query.ContractId && !c.IsDeleted
                         && (c.SellerOrLandlordId == userId || c.BuyerOrTenantId == userId || isAdmin))
                .Select(c => new
                {
                    c.Id,
                    c.ContractType,
                    c.Status,
                    c.Amount,
                    c.Deposit,
                    c.SellerOrLandlordId,
                    c.BuyerOrTenantId,
                    CurrencyCode = c.Currency.Code   
                })
                .FirstOrDefaultAsync(ct)
                ?? throw Problems.NotFound("Ugovor nije pronađen.");

            var installmentRows = await ctx.RentInstallments.AsNoTracking()
                .Where(i => i.ContractId == contract.Id && !i.IsDeleted)
                .Select(i => new InstallmentFacts(i.Id, i.DueDate, i.Amount, i.Status))
                .ToListAsync(ct);

            var items = await ctx.Transactions.AsNoTracking()
                .Where(t => t.ContractId == contract.Id && !t.IsDeleted)
                .OrderByDescending(t => t.PaymentDate).ThenByDescending(t => t.Id)
                .Take(MaxHistoryItems)
                .Select(TransactionProjections.Item(userId, isAdmin))
                .ToListAsync(ct);

            var facts = items.Select(t => new PaymentFacts(
                t.Purpose, t.Status, t.OriginalAmount, t.InstallmentId,
                t.Refunds.Where(r => r.Status == RefundStatus.Completed).Sum(r => r.ContractAmount))).ToList();
            var installments = PaymentSummaries.Installments(installmentRows, facts, today);

            var allowed = TransactionRules.AllowedPurposes(contract.ContractType, contract.Status);
            if (contract.Deposit is null or <= 0) allowed.Remove(TransactionPurpose.Deposit);
            if (!installments.Any(i => i.Status == InstallmentStatus.Unpaid && i.Remaining > 0)) allowed.Remove(TransactionPurpose.Rent);

            var isPayer = contract.BuyerOrTenantId == userId;

            return new ContractPaymentsDto
            {
                ContractId = contract.Id,
                ContractType = contract.ContractType,
                ContractStatus = contract.Status,
                DocumentNumber = ContractDocumentNumber.For(contract.ContractType, contract.Id),
                CurrencyCode = contract.CurrencyCode,
                IsPayer = isPayer,
                IsReceiver = !isPayer && (contract.SellerOrLandlordId == userId || isAdmin),
                AllowedPurposes = allowed,
                Summary = PaymentSummaries.Summary(contract.ContractType, contract.Amount, contract.Deposit, installments, facts),
                Installments = installments,
                Transactions = items
            };
        }
    }
}
