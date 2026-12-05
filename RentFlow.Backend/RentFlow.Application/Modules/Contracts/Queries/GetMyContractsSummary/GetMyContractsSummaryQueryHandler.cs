using RentFlow.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace RentFlow.Application.Modules.Contracts.Queries.GetMyContractsSummary
{
    public sealed class GetMyContractsSummaryQueryHandler(IAppDbContext ctx, IAppCurrentUser currentUser)
    : IRequestHandler<GetMyContractsSummaryQuery, GetMyContractsSummaryQueryDto>
    {
        public async Task<GetMyContractsSummaryQueryDto> Handle(GetMyContractsSummaryQuery query, CancellationToken ct)
        {
            var userId = currentUser.UserId;
            var contracts = ctx.Contracts.AsNoTracking()
                .Where(c => !c.IsDeleted && (c.SellerOrLandlordId == userId || c.BuyerOrTenantId == userId));

            if (query.PropertyId is { } propertyId)
                contracts = contracts.Where(c => c.Request.Listing.PropertyId == propertyId);

            if (query.Type is { } type) contracts = contracts.Where(c => c.ContractType == type);

            var counts = await contracts
                .GroupBy(c => c.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToListAsync(ct);

            int Of(ContractStatus s) => counts.FirstOrDefault(c => c.Status == s)?.Count ?? 0;

            return new GetMyContractsSummaryQueryDto
            {
                Total = counts.Sum(c => c.Count),
                Draft = Of(ContractStatus.Draft),
                Active = Of(ContractStatus.Active),
                Completed = Of(ContractStatus.Completed),
                Terminated = Of(ContractStatus.Terminated)
            };
        }
    }
}
