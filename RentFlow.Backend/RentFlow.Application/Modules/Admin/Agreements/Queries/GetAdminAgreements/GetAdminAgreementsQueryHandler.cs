using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Admin.Common;

namespace RentFlow.Application.Modules.Admin.Agreements.Queries.GetAdminAgreements;

public sealed class GetAdminAgreementsQueryHandler(IAppDbContext ctx, IAppCurrentUser currentUser)
    : IRequestHandler<GetAdminAgreementsQuery, PageResult<GetAdminAgreementsQueryDto>>
{
    public async Task<PageResult<GetAdminAgreementsQueryDto>> Handle(GetAdminAgreementsQuery request, CancellationToken ct)
    {
        if (!currentUser.IsAdmin) throw Problems.NotFound("Stranica nije pronađena.");

        var contracts = ctx.Contracts.AsNoTracking().Where(c => !c.IsDeleted);

        if (request.Status is { } status) contracts = contracts.Where(c => c.Status == status);
        if (request.From is { } from) contracts = contracts.Where(c => c.StartDate >= from);
        if (request.To is { } to) contracts = contracts.Where(c => c.StartDate <= to);
        if (request.ContractId is { } contractId) contracts = contracts.Where(c => c.Id == contractId);

        var total = await contracts.CountAsync(ct);

        var rows = await contracts
            .OrderByDescending(c => c.StartDate).ThenByDescending(c => c.Id)
            .Skip(AdminPaging.Skip(request.PageNumber, request.PageSize))
            .Take(request.PageSize)
            .Select(c => new
            {
                c.Id,
                c.ContractType,
                c.Status,
                c.StartDate,
                c.EndDate,
                c.CompletedOn,
                c.Amount,
                c.Deposit,
                c.CreatedAtUtc,
                CurrencyCode = c.Currency.Code,   
                PropertyId = c.Request.Listing.PropertyId,
                PropertyTitle = c.Request.Listing.Title,
                CityName = c.Request.Listing.Property.City.Name,
                FirstId = c.SellerOrLandlordId,
                FirstFirst = c.SellerOrLandlord.Firstname,
                FirstLast = c.SellerOrLandlord.Lastname,
                SecondId = c.BuyerOrTenantId,
                SecondFirst = c.BuyerOrTenant.Firstname,
                SecondLast = c.BuyerOrTenant.Lastname
            })
            .ToListAsync(ct);

        var ids = rows.Select(r => r.Id).ToList();

        var paymentRows = await ctx.Transactions.AsNoTracking()
            .Where(t => !t.IsDeleted && ids.Contains(t.ContractId))
            .GroupBy(t => t.ContractId)
            .Select(g => new { ContractId = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var refundRows = await ctx.Refunds.AsNoTracking()
            .Where(r => !r.IsDeleted && ids.Contains(r.Transaction.ContractId))
            .GroupBy(r => r.Transaction.ContractId)
            .Select(g => new { ContractId = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var payments = AdminAgreementRules.ToCounts(paymentRows.Select(x => (x.ContractId, x.Count)));
        var refunds = AdminAgreementRules.ToCounts(refundRows.Select(x => (x.ContractId, x.Count)));

        return new PageResult<GetAdminAgreementsQueryDto>
        {
            Items = rows.Select(c => new GetAdminAgreementsQueryDto
            {
                Id = c.Id,
                ContractType = c.ContractType,
                Status = c.Status,
                StartDate = c.StartDate,
                EndDate = c.EndDate,
                CompletedOn = c.CompletedOn,
                Amount = c.Amount,
                CurrencyCode = c.CurrencyCode,
                Deposit = c.Deposit,
                PropertyId = c.PropertyId,
                PropertyTitle = c.PropertyTitle,
                CityName = c.CityName,
                FirstPartyId = c.FirstId,
                FirstPartyName = AdminUserRules.FullName(c.FirstFirst, c.FirstLast),
                SecondPartyId = c.SecondId,
                SecondPartyName = AdminUserRules.FullName(c.SecondFirst, c.SecondLast),
                CreatedAtUtc = c.CreatedAtUtc,
                PaymentCount = AdminAgreementRules.CountFor(payments, c.Id),
                RefundCount = AdminAgreementRules.CountFor(refunds, c.Id)
            }).ToList(),
            PageSize = request.PageSize,
            CurrentPage = request.PageNumber,
            IncludedTotal = true,
            TotalItems = total,
            TotalPages = (int)Math.Ceiling(total / (double)request.PageSize)
        };
    }
}