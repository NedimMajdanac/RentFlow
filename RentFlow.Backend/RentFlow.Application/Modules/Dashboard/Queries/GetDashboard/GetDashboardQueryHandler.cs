using RentFlow.Application.Modules.Dashboard.Common;
using RentFlow.Application.Modules.Ledger.Queries.GetLedgerSummary;
using RentFlow.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace RentFlow.Application.Modules.Dashboard.Queries.GetDashboard
{
    public sealed class GetDashboardQueryHandler(IAppDbContext ctx, IAppCurrentUser currentUser, ISender sender, TimeProvider time)
    : IRequestHandler<GetDashboardQuery, DashboardDto>
    {
        private const int ListSize = 5;
        private const int MaxInstallments = 500;

        private sealed record AgreementBlock(int Active, int Draft, int EndingSoon, List<DashboardAgreementDto> Items);

        public async Task<DashboardDto> Handle(GetDashboardQuery request, CancellationToken ct)
        {
            var me = currentUser.UserId ?? throw new UnauthorizedException("Korisnik nije prijavljen.");
            var now = time.GetUtcNow().UtcDateTime;
            var today = DateOnly.FromDateTime(now);

            var user = await ctx.Users.AsNoTracking()   
                .Where(u => u.Id == me && !u.IsDeleted)
                .Select(u => new { u.Firstname })
                .FirstOrDefaultAsync(ct)
                ?? throw Problems.NotFound("Korisnik nije pronađen.");

            var isOwner = await ctx.Properties.AnyAsync(p => !p.IsDeleted && p.OwnerId == me, ct);
            var isParticipant = await ctx.Requests.AnyAsync(r => !r.IsDeleted && r.RequesterId == me, ct)
                                || await ctx.Contracts.AnyAsync(c => !c.IsDeleted && c.BuyerOrTenantId == me, ct);

            return new DashboardDto
            {
                FirstName = user.Firstname,
                Today = today,
                IsOwner = isOwner,
                IsParticipant = isParticipant,
                IsAdmin = currentUser.IsAdmin,
                Owner = isOwner ? await LoadOwnerAsync(me, now, today, ct) : null,
                Participant = isParticipant ? await LoadParticipantAsync(me, today, ct) : null,
                Finance = await LoadFinanceAsync(today, ct)
            };
        }

        private async Task<DashboardOwnerDto> LoadOwnerAsync(int me, DateTime now, DateOnly today, CancellationToken ct)
        {
            var propertyIds = await ctx.Properties.AsNoTracking()
                .Where(p => !p.IsDeleted && p.OwnerId == me)
                .Select(p => p.Id)
                .ToListAsync(ct);

            var openListings = (await ctx.Listings.AsNoTracking()
                    .Where(l => !l.IsDeleted && l.Status != ListingStatus.Closed && l.Property.OwnerId == me)
                    .Select(l => new { l.PropertyId, l.Status, l.CreatedAtUtc, l.Id })
                    .ToListAsync(ct))
                .Select(l => new ListingRow(l.PropertyId, l.Status, l.CreatedAtUtc, l.Id))
                .ToList();

            var listingStatuses = await ctx.Listings.AsNoTracking()
                .Where(l => !l.IsDeleted && l.Property.OwnerId == me)
                .GroupBy(l => l.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToListAsync(ct);

            var since = now.AddDays(-30);
            var views = await ctx.ListingViews.AsNoTracking()   
                .CountAsync(v => !v.IsDeleted && v.Listing.Property.OwnerId == me && v.CreatedAtUtc >= since, ct);

            var pending = ctx.Requests.AsNoTracking()
                .Where(r => !r.IsDeleted && r.Status == RequestStatus.Pending && r.Listing.Property.OwnerId == me);

            var pendingCount = await pending.CountAsync(ct);
            var pendingItems = await pending
                .OrderByDescending(r => r.CreatedAtUtc).ThenByDescending(r => r.Id)
                .Take(ListSize)
                .Select(r => new
                {
                    r.Id,
                    r.ListingId,
                    ListingTitle = r.Listing.Title,
                    r.Listing.ListingType,
                    First = r.Requester.Firstname,
                    Last = r.Requester.Lastname,
                    r.CreatedAtUtc,
                    r.DesiredStartDate,
                    r.DesiredEndDate
                })
                .ToListAsync(ct);

            var agreements = await LoadAgreementsAsync(me, asLandlord: true, today, ct);

            var toConfirm = await ctx.Transactions.AsNoTracking()
                .CountAsync(t => !t.IsDeleted && t.Status == TransactionStatus.Pending
                              && t.Contract.SellerOrLandlordId == me && t.Contract.BuyerOrTenantId != me, ct);

            var balances = await LoadBalancesAsync(me, asLandlord: true, dueBefore: today, ct);

            return new DashboardOwnerDto
            {
                Properties = DashboardRules.PropertyCounts(propertyIds, openListings),
                Listings = DashboardRules.ListingCounts(listingStatuses.Select(x => (x.Status, x.Count))),
                ViewsLast30Days = views,
                PendingRequests = pendingCount,
                PendingRequestItems = pendingItems.Select(r => new DashboardRequestDto
                {
                    Id = r.Id,
                    ListingId = r.ListingId,
                    ListingTitle = r.ListingTitle,
                    ListingType = r.ListingType,
                    PersonName = $"{r.First} {r.Last}".Trim(),
                    CreatedAtUtc = r.CreatedAtUtc,
                    DesiredStartDate = r.DesiredStartDate,
                    DesiredEndDate = r.DesiredEndDate
                }).ToList(),
                ActiveAgreements = agreements.Active,
                DraftAgreements = agreements.Draft,
                EndingSoon = agreements.EndingSoon,
                AgreementItems = agreements.Items,
                PaymentsToConfirm = toConfirm,
                Overdue = DashboardRules.Overdue(balances, today)
            };
        }

        private async Task<DashboardParticipantDto> LoadParticipantAsync(int me, DateOnly today, CancellationToken ct)
        {
            var requestStatuses = await ctx.Requests.AsNoTracking()
                .Where(r => !r.IsDeleted && r.RequesterId == me)
                .GroupBy(r => r.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToListAsync(ct);

            var pendingItems = await ctx.Requests.AsNoTracking()
                .Where(r => !r.IsDeleted && r.RequesterId == me && r.Status == RequestStatus.Pending)
                .OrderByDescending(r => r.CreatedAtUtc).ThenByDescending(r => r.Id)
                .Take(ListSize)
                .Select(r => new
                {
                    r.Id,
                    r.ListingId,
                    ListingTitle = r.Listing.Title,
                    r.Listing.ListingType,
                    First = r.Listing.Property.Owner.Firstname,
                    Last = r.Listing.Property.Owner.Lastname,
                    r.CreatedAtUtc,
                    r.DesiredStartDate,
                    r.DesiredEndDate
                })
                .ToListAsync(ct);

            var agreements = await LoadAgreementsAsync(me, asLandlord: false, today, ct);

            var announced = await ctx.Transactions.AsNoTracking()
                .CountAsync(t => !t.IsDeleted && t.Status == TransactionStatus.Pending && t.Contract.BuyerOrTenantId == me, ct);

            var balances = await LoadBalancesAsync(me, asLandlord: false, dueBefore: null, ct);

            return new DashboardParticipantDto
            {
                Requests = DashboardRules.RequestCounts(requestStatuses.Select(x => (x.Status, x.Count))),
                PendingRequestItems = pendingItems.Select(r => new DashboardRequestDto
                {
                    Id = r.Id,
                    ListingId = r.ListingId,
                    ListingTitle = r.ListingTitle,
                    ListingType = r.ListingType,
                    PersonName = $"{r.First} {r.Last}".Trim(),
                    CreatedAtUtc = r.CreatedAtUtc,
                    DesiredStartDate = r.DesiredStartDate,
                    DesiredEndDate = r.DesiredEndDate
                }).ToList(),
                ActiveAgreements = agreements.Active,
                DraftAgreements = agreements.Draft,
                EndingSoon = agreements.EndingSoon,
                AgreementItems = agreements.Items,
                PaymentsAnnounced = announced,
                Overdue = DashboardRules.Overdue(balances, today),
                NextDue = DashboardRules.NextDue(balances, today)
            };
        }

        private async Task<AgreementBlock> LoadAgreementsAsync(int me, bool asLandlord, DateOnly today, CancellationToken ct)
        {
            var contracts = ctx.Contracts.AsNoTracking().Where(c => !c.IsDeleted);
            contracts = asLandlord ? contracts.Where(c => c.SellerOrLandlordId == me) : contracts.Where(c => c.BuyerOrTenantId == me);

            var byStatus = (await contracts
                    .GroupBy(c => c.Status)
                    .Select(g => new { Status = g.Key, Count = g.Count() })
                    .ToListAsync(ct))
                .Select(x => (x.Status, x.Count))
                .ToList();

            var soon = today.AddDays(DashboardRules.EndingSoonDays);
            var endingSoon = await contracts.CountAsync(
                c => c.ContractType == ContractType.Rent && c.Status == ContractStatus.Active
                     && c.EndDate != null && c.EndDate >= today && c.EndDate <= soon, ct);

            var rows = await contracts
                .Where(c => c.Status == ContractStatus.Active)
                .OrderBy(c => c.EndDate == null).ThenBy(c => c.EndDate).ThenByDescending(c => c.Id)
                .Take(ListSize)
                .Select(c => new
                {
                    c.Id,
                    c.ContractType,
                    c.Status,
                    c.StartDate,
                    c.EndDate,
                    c.Amount,
                    CurrencyCode = c.Currency.Code,   
                    PropertyTitle = c.Request.Listing.Title,
                    TenantFirst = c.BuyerOrTenant.Firstname,
                    TenantLast = c.BuyerOrTenant.Lastname,
                    LandlordFirst = c.SellerOrLandlord.Firstname,
                    LandlordLast = c.SellerOrLandlord.Lastname
                })
                .ToListAsync(ct);

            return new AgreementBlock(
                DashboardRules.CountOf(byStatus, ContractStatus.Active),
                DashboardRules.CountOf(byStatus, ContractStatus.Draft),
                endingSoon,
                rows.Select(c => new DashboardAgreementDto
                {
                    Id = c.Id,
                    ContractType = c.ContractType,
                    Status = c.Status,
                    PropertyTitle = c.PropertyTitle,
                    OtherPartyName = (asLandlord ? $"{c.TenantFirst} {c.TenantLast}" : $"{c.LandlordFirst} {c.LandlordLast}").Trim(),
                    StartDate = c.StartDate,
                    EndDate = c.EndDate,
                    Amount = c.Amount,
                    CurrencyCode = c.CurrencyCode,
                    EndsSoon = DashboardRules.IsEndingSoon(c.ContractType, c.Status, c.EndDate, today)
                }).ToList());
        }

        private async Task<List<InstallmentBalance>> LoadBalancesAsync(int me, bool asLandlord, DateOnly? dueBefore, CancellationToken ct)
        {
            var installments = ctx.RentInstallments.AsNoTracking()
                .Where(i => !i.IsDeleted && i.Status == InstallmentStatus.Unpaid
                            && !i.Contract.IsDeleted && i.Contract.ContractType == ContractType.Rent
                            && i.Contract.Status != ContractStatus.Draft);   

            installments = asLandlord
                ? installments.Where(i => i.Contract.SellerOrLandlordId == me)
                : installments.Where(i => i.Contract.BuyerOrTenantId == me);

            if (dueBefore is { } before) installments = installments.Where(i => i.DueDate < before);

            var rows = await installments
                .OrderBy(i => i.DueDate).ThenBy(i => i.Id)
                .Take(MaxInstallments)
                .Select(i => new
                {
                    i.Id,
                    i.ContractId,
                    Title = i.Contract.Request.Listing.Title,
                    i.DueDate,
                    i.Amount,
                    Code = i.Currency.Code   
                })
                .ToListAsync(ct);

            if (rows.Count == 0) return [];

            var ids = rows.Select(r => r.Id).ToList();

            var paid = await ctx.Transactions.AsNoTracking()
                .Where(t => !t.IsDeleted && t.Status == TransactionStatus.Completed
                            && t.InstallmentId != null && ids.Contains(t.InstallmentId.Value))
                .GroupBy(t => t.InstallmentId!.Value)
                .Select(g => new { Id = g.Key, Sum = g.Sum(t => t.OriginalAmount) })
                .ToListAsync(ct);

            var refunded = await ctx.Refunds.AsNoTracking()
                .Where(r => !r.IsDeleted && r.Status == RefundStatus.Completed
                            && r.Transaction.InstallmentId != null && ids.Contains(r.Transaction.InstallmentId.Value))
                .GroupBy(r => r.Transaction.InstallmentId!.Value)
                .Select(g => new { Id = g.Key, Sum = g.Sum(r => r.ContractAmount) })
                .ToListAsync(ct);

            return DashboardRules.Balances(
                rows.Select(r => new InstallmentRow(r.Id, r.ContractId, r.Title, r.DueDate, r.Amount, r.Code)),
                DashboardRules.SumById(paid.Select(x => (x.Id, x.Sum))),
                DashboardRules.SumById(refunded.Select(x => (x.Id, x.Sum))));
        }

        private async Task<DashboardFinanceDto> LoadFinanceAsync(DateOnly today, CancellationToken ct)
        {
            var monthStart = DashboardRules.MonthStart(today);

            var month = await sender.Send(new GetLedgerSummaryQuery { Status = LedgerStatus.Completed, From = monthStart }, ct);
            var all = await sender.Send(new GetLedgerSummaryQuery { Status = LedgerStatus.Completed }, ct);

            return new DashboardFinanceDto { MonthStart = monthStart, ThisMonth = month.Totals, AllTime = all.Totals };
        }
    }
}
