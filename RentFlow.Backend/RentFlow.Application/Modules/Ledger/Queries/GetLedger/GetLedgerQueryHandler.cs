using RentFlow.Application.Modules.Ledger.Common;
using RentFlow.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace RentFlow.Application.Modules.Ledger.Queries.GetLedger
{
    public sealed class GetLedgerQueryHandler(IAppDbContext ctx, IAppCurrentUser currentUser)
    : IRequestHandler<GetLedgerQuery, PageResult<LedgerEntryDto>>
    {
        public async Task<PageResult<LedgerEntryDto>> Handle(GetLedgerQuery request, CancellationToken ct)
        {
            if (request.AllRecords && !currentUser.IsAdmin) throw Problems.NotFound("Stranica nije pronađena.");

            var userId = currentUser.UserId ?? throw new UnauthorizedException("Korisnik nije prijavljen.");
            var ascending = request.Order == LedgerOrder.Oldest;
            var skip = (request.PageNumber - 1) * request.PageSize;
            var window = skip + request.PageSize;

            var withPayments = request.Kind != LedgerKind.Refund;
            var withRefunds = request.Kind != LedgerKind.Payment;

            var payments = ctx.LedgerPayments(request, userId, request.AllRecords);
            var refunds = ctx.LedgerRefunds(request, userId, request.AllRecords);

            var paymentCount = withPayments ? await payments.CountAsync(ct) : 0;
            var refundCount = withRefunds ? await refunds.CountAsync(ct) : 0;

            var paymentRows = withPayments && paymentCount > 0
                ? await payments.Ordered(ascending).Take(window).ToRows().ToListAsync(ct)
                : [];
            var refundRows = withRefunds && refundCount > 0
                ? await refunds.Ordered(ascending).Take(window).ToRows().ToListAsync(ct)
                : [];

            var page = LedgerRules.MergePage(paymentRows, refundRows, skip, request.PageSize, request.Order);

            return new PageResult<LedgerEntryDto>
            {
                Items = page.Select(r => LedgerMapper.ToDto(r, userId, request.AllRecords)).ToList(),
                TotalItems = paymentCount + refundCount,
                PageSize = request.PageSize,
                CurrentPage = request.PageNumber,
                IncludedTotal = true,
                TotalPages = (int)Math.Ceiling((paymentCount + refundCount) / (double)request.PageSize)
            };
        }
    }
}
