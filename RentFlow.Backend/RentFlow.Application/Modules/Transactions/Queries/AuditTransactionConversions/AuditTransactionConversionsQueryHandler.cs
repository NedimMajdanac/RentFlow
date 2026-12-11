using RentFlow.Application.Modules.Transactions.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace RentFlow.Application.Modules.Transactions.Queries.AuditTransactionConversions
{
    public sealed class AuditTransactionConversionsQueryHandler(IAppDbContext ctx, IAppCurrentUser currentUser)
    : IRequestHandler<AuditTransactionConversionsQuery, ConversionAuditDto>
    {
        private const int BatchSize = 500;
        private const int MaxReported = 100;

        public async Task<ConversionAuditDto> Handle(AuditTransactionConversionsQuery request, CancellationToken ct)
        {
            if (!currentUser.IsAdmin) throw Problems.NotFound("Stranica nije pronađena.");

            var checkedCount = 0;
            var inconsistent = 0;
            var reported = new List<ConversionAuditItemDto>();
            var lastId = 0;

            while (true)
            {
                var batch = await ctx.Transactions.AsNoTracking()
                    .Where(x => !x.IsDeleted && x.Id > lastId)
                    .OrderBy(x => x.Id)
                    .Take(BatchSize)
                    .Select(x => new
                    {
                        x.Id,
                        x.ContractId,
                        x.BaseCurrencyCode,
                        x.OriginalAmount,
                        x.OriginalRateToBase,
                        x.PaidAmount,
                        x.PaidRateToBase,
                        x.AppliedRate,
                        x.PaymentDate,
                        x.ExchangeRateId,
                        x.RateValidFromUtc,
                        x.RoundingRuleVersion,
                        OriginalCode = x.OriginalCurrency.Code,   
                        PaidCode = x.PaidCurrency.Code
                    })
                    .ToListAsync(ct);

                if (batch.Count == 0) break;

                foreach (var t in batch)
                {
                    var problems = ConversionVerifier.Check(new ConversionSnapshot(
                        t.BaseCurrencyCode, t.OriginalCode, t.OriginalAmount, t.OriginalRateToBase,
                        t.PaidCode, t.PaidAmount, t.PaidRateToBase, t.AppliedRate,
                        t.PaymentDate, t.ExchangeRateId, t.RateValidFromUtc, t.RoundingRuleVersion));

                    checkedCount++;
                    if (problems.Count == 0) continue;

                    inconsistent++;
                    if (reported.Count < MaxReported)
                        reported.Add(new ConversionAuditItemDto { TransactionId = t.Id, ContractId = t.ContractId, Problems = problems });
                }

                lastId = batch[^1].Id;
            }

            return new ConversionAuditDto
            {
                Checked = checkedCount,
                Inconsistent = inconsistent,
                Truncated = inconsistent > reported.Count,
                Items = reported
            };
        }
    }
}
