using RentFlow.Application.Modules.Contracts.Common;
using RentFlow.Application.Modules.Contracts.Documents;
using RentFlow.Application.Modules.Properties.Common;
using RentFlow.Application.Modules.Requests.Common;
using RentFlow.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace RentFlow.Application.Modules.Contracts.Queries.GetContractById
{
    public sealed class GetContractByIdQueryHandler(IAppDbContext ctx, IAppCurrentUser currentUser, TimeProvider time)
    : IRequestHandler<GetContractByIdQuery, GetContractByIdQueryDto>
    {
        public async Task<GetContractByIdQueryDto> Handle(GetContractByIdQuery query, CancellationToken ct)
        {
            var userId = currentUser.UserId;
            var isAdmin = currentUser.IsAdmin;

            var x = await ctx.Contracts.AsNoTracking()
                .Where(c => c.Id == query.Id && !c.IsDeleted
                         && (c.SellerOrLandlordId == userId || c.BuyerOrTenantId == userId || isAdmin))
                .Select(c => new
                {
                    c.Id,
                    c.RequestId,
                    c.ContractType,
                    c.Status,
                    c.StartDate,
                    c.EndDate,
                    c.Amount,
                    c.CurrencyId,
                    c.Deposit,
                    c.CreatedAtUtc,
                    c.SellerOrLandlordId,
                    c.BuyerOrTenantId,
                    CurrencyCode = c.Currency.Code,   
                    RequestStatus = c.Request.Status,
                    ListingStatus = c.Request.Listing.Status,
                    Property = new ContractPropertyDto
                    {
                        PropertyId = c.Request.Listing.PropertyId,
                        ListingId = c.Request.ListingId,
                        Title = c.Request.Listing.Title,
                        Address = c.Request.Listing.Property.Address,
                        CityName = c.Request.Listing.Property.City.Name,
                        PropertyType = c.Request.Listing.Property.PropertyType,
                        MainImageUrl = c.Request.Listing.Property.Images
                            .Where(i => !i.IsDeleted)
                            .OrderByDescending(i => i.IsMain).ThenBy(i => i.SortOrder)
                            .Select(i => i.Url).FirstOrDefault()
                    },
                    L = new
                    {
                        c.SellerOrLandlord.Id,
                        c.SellerOrLandlord.Firstname,
                        c.SellerOrLandlord.Lastname,
                        c.SellerOrLandlord.IsVerified,
                        c.SellerOrLandlord.ProfileImageUrl,
                        c.SellerOrLandlord.CreatedAtUtc,
                        c.SellerOrLandlord.Phone,
                        c.SellerOrLandlord.Email
                    },
                    T = new
                    {
                        c.BuyerOrTenant.Id,
                        c.BuyerOrTenant.Firstname,
                        c.BuyerOrTenant.Lastname,
                        c.BuyerOrTenant.IsVerified,
                        c.BuyerOrTenant.ProfileImageUrl,
                        c.BuyerOrTenant.CreatedAtUtc,
                        c.BuyerOrTenant.Phone,
                        c.BuyerOrTenant.Email
                    }
                })
                .FirstOrDefaultAsync(ct)
                ?? throw Problems.NotFound("Ugovor nije pronađen.");

            var isLandlord = x.SellerOrLandlordId == userId;
            var isTenant = x.BuyerOrTenantId == userId;
            var manage = (isLandlord || isAdmin) && !isTenant;   

            var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
            var draft = x.Status == ContractStatus.Draft;
            var active = x.Status == ContractStatus.Active;
            var ended = x.EndDate is { } end && end <= today;

            // Activating needs the same things the activate action checks: an accepted request, a reserved listing
            // and no clash with another contract. Evaluated here so the screen can explain a disabled button.
            var canActivate = manage && draft
                && x.RequestStatus == RequestStatus.Accepted
                && x.ListingStatus == ListingStatus.Reserved
                && x.StartDate >= today
                && await ctx.FindContractConflictAsync(
                       x.Property.PropertyId, x.ContractType, x.StartDate, x.EndDate, x.Id, ct) is null;

            int? days = x.EndDate is { } e ? e.DayNumber - x.StartDate.DayNumber : null;

            return new GetContractByIdQueryDto
            {
                Id = x.Id,
                RequestId = x.RequestId,
                ContractType = x.ContractType,
                Status = x.Status,
                StartDate = x.StartDate,
                EndDate = x.EndDate,
                DurationDays = days,
                DurationMonths = x.EndDate is { } en ? ContractTermsRules.Months(x.StartDate, en) : null,
                Amount = x.Amount,
                CurrencyId = x.CurrencyId,
                CurrencyCode = x.CurrencyCode,
                Deposit = x.Deposit,
                CreatedAtUtc = x.CreatedAtUtc,
                IsLandlord = isLandlord,
                IsTenant = isTenant,
                CanEdit = manage && draft,
                CanActivate = canActivate,
                CanTerminate = manage && (draft || active),
                CanComplete = manage && active && x.ContractType == ContractType.Rent && ended,
                Property = x.Property,
                Landlord = Party(x.L.Id, x.L.Firstname, x.L.Lastname, x.L.IsVerified, x.L.ProfileImageUrl, x.L.CreatedAtUtc, x.L.Phone, x.L.Email),
                Tenant = Party(x.T.Id, x.T.Firstname, x.T.Lastname, x.T.IsVerified, x.T.ProfileImageUrl, x.T.CreatedAtUtc, x.T.Phone, x.T.Email),
                DocumentNumber = ContractDocumentNumber.For(x.ContractType, x.Id),
            };
        }

        // both parties have already agreed (the request was accepted), so they see each other's contact data
        private static RequestPartyDto Party(int id, string first, string last, bool verified, string? image,
            DateTime since, string? phone, string email) => new()
            {
                Id = id,
                Name = $"{first} {last}".Trim(),
                IsVerified = verified,
                ProfileImageUrl = image,
                MemberSinceUtc = since,
                Contact = new RequestContactDto { Phone = phone, Email = email }
            };
    }
}
