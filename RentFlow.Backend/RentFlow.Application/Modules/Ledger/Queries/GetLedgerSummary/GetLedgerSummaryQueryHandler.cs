using RentFlow.Application.Modules.Ledger.Common;
using RentFlow.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace RentFlow.Application.Modules.Ledger.Queries.GetLedgerSummary
{
    public sealed class GetLedgerSummaryQueryHandler(IAppDbContext ctx, IAppCurrentUser currentUser)
    : IRequestHandler<GetLedgerSummaryQuery, LedgerSummaryDto>
    {
        public async Task<LedgerSummaryDto> Handle(GetLedgerSummaryQuery request, CancellationToken ct)
        {
            if (request.AllRecords && !currentUser.IsAdmin) throw Problems.NotFound("Stranica nije pronađena.");

            var userId = currentUser.UserId ?? throw new UnauthorizedException("Korisnik nije prijavljen.");
            var all = request.AllRecords;

            var withPayments = request.Kind != LedgerKind.Refund;
            var withRefunds = request.Kind != LedgerKind.Payment;

            var payments = ctx.LedgerPayments(request, userId, all);
            var refunds = ctx.LedgerRefunds(request, userId, all);

            var paymentStatuses = withPayments
                ? await payments.GroupBy(t => t.Status).Select(g => new { Status = g.Key, Count = g.Count() }).ToListAsync(ct)
                : [];
            var refundStatuses = withRefunds
                ? await refunds.GroupBy(r => r.Status).Select(g => new { Status = g.Key, Count = g.Count() }).ToListAsync(ct)
                : [];

            int Of(LedgerStatus s) =>
                paymentStatuses.Where(x => LedgerRules.ToLedgerStatus(x.Status) == s).Sum(x => x.Count)
                + refundStatuses.Where(x => LedgerRules.ToLedgerStatus(x.Status) == s).Sum(x => x.Count);

            var paymentFlows = withPayments ? await PaymentFlows(payments, userId, all, ct) : [];
            var refundFlows = withRefunds ? await RefundFlows(refunds, userId, all, ct) : [];

            return new LedgerSummaryDto
            {
                PaymentCount = paymentStatuses.Sum(x => x.Count),
                RefundCount = refundStatuses.Sum(x => x.Count),
                PendingCount = Of(LedgerStatus.Pending),
                CompletedCount = Of(LedgerStatus.Completed),
                FailedCount = Of(LedgerStatus.Failed),
                Totals = LedgerRules.MergeTotals(paymentFlows, refundFlows)
            };
        }

        /// <summary>
        /// For a user: the payments they received are incoming, the ones they made are outgoing.
        /// In the view of all records every payment is money paid in (incoming).
        /// </summary>
        private static async Task<List<CurrencyFlow>> PaymentFlows(
            IQueryable<Domain.Entities.Finance.TransactionEntity> payments, int userId, bool all, CancellationToken ct)
        {
            var completed = payments.Where(t => t.Status == TransactionStatus.Completed);

            var rows = all
                ? await completed.GroupBy(t => t.PaidCurrency.Code)   
                    .Select(g => new { Code = g.Key, In = g.Sum(t => t.PaidAmount), Out = 0m })
                    .ToListAsync(ct)
                : await completed.GroupBy(t => t.PaidCurrency.Code)
                    .Select(g => new
                    {
                        Code = g.Key,
                        In = g.Sum(t => t.Contract.SellerOrLandlordId == userId ? t.PaidAmount : 0m),
                        Out = g.Sum(t => t.Contract.BuyerOrTenantId == userId ? t.PaidAmount : 0m)
                    })
                    .ToListAsync(ct);

            return rows.Select(r => new CurrencyFlow(r.Code, r.In, r.Out)).ToList();
        }

        /// <summary>
        /// For a user: the refunds they got back are incoming, the ones they paid out are outgoing.
        /// In the view of all records every refund is money paid out (outgoing).
        /// </summary>
        private static async Task<List<CurrencyFlow>> RefundFlows(
            IQueryable<Domain.Entities.Finance.RefundEntity> refunds, int userId, bool all, CancellationToken ct)
        {
            var completed = refunds.Where(r => r.Status == RefundStatus.Completed);

            var rows = all
                ? await completed.GroupBy(r => r.Currency.Code)
                    .Select(g => new { Code = g.Key, In = 0m, Out = g.Sum(r => r.Amount) })
                    .ToListAsync(ct)
                : await completed.GroupBy(r => r.Currency.Code)
                    .Select(g => new
                    {
                        Code = g.Key,
                        In = g.Sum(r => r.Transaction.Contract.BuyerOrTenantId == userId ? r.Amount : 0m),
                        Out = g.Sum(r => r.Transaction.Contract.SellerOrLandlordId == userId ? r.Amount : 0m)
                    })
                    .ToListAsync(ct);

            return rows.Select(r => new CurrencyFlow(r.Code, r.In, r.Out)).ToList();
        }
    }
}
