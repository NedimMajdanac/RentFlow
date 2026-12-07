using RentFlow.Application.Modules.Contracts.Common;
using RentFlow.Application.Modules.Contracts.Documents;
using RentFlow.Application.Modules.Properties.Common;
using RentFlow.Application.Modules.Requests.Common;
using RentFlow.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace RentFlow.Application.Modules.Sales.Queries.GetSaleById
{
    public sealed class GetSaleByIdQueryHandler(IAppDbContext ctx, IAppCurrentUser currentUser)
    : IRequestHandler<GetSaleByIdQuery, GetSaleByIdQueryDto>
    {
        public async Task<GetSaleByIdQueryDto> Handle(GetSaleByIdQuery query, CancellationToken ct)
        {
            var userId = currentUser.UserId;
            var isAdmin = currentUser.IsAdmin;

            var x = await ctx.Contracts.AsNoTracking()
                .Where(c => c.Id == query.Id && c.ContractType == ContractType.Sale && !c.IsDeleted
                         && (c.SellerOrLandlordId == userId || c.BuyerOrTenantId == userId || isAdmin))
                .Select(c => new
                {
                    c.Id,
                    c.RequestId,
                    c.Status,
                    c.Amount,
                    c.CurrencyId,
                    c.StartDate,
                    c.CompletedOn,
                    c.CreatedAtUtc,
                    c.SellerOrLandlordId,
                    c.BuyerOrTenantId,
                    CurrencyCode = c.Currency.Code,   
                    RequestStatus = c.Request.Status,
                    ListingStatus = c.Request.Listing.Status,
                    ListingPrice = c.Request.Listing.Price,
                    ListingCurrency = c.Request.Listing.Currency.Code,
                    ListingNegotiable = c.Request.Listing.IsNegotiable,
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
                    S = new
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
                    B = new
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
                ?? throw Problems.NotFound("Prodaja nije pronađena.");

            var isSeller = x.SellerOrLandlordId == userId;
            var isBuyer = x.BuyerOrTenantId == userId;
            var manage = (isSeller || isAdmin) && !isBuyer;   

            var draft = x.Status == ContractStatus.Draft;
            var active = x.Status == ContractStatus.Active;
            var coherent = x.RequestStatus == RequestStatus.Accepted && x.ListingStatus == ListingStatus.Reserved;

            var canActivate = manage && draft && coherent
                && await ctx.FindContractConflictAsync(x.Property.PropertyId, ContractType.Sale, null, null, x.Id, ct) is null;

            return new GetSaleByIdQueryDto
            {
                Id = x.Id,
                RequestId = x.RequestId,
                Status = x.Status,
                Price = x.Amount,
                CurrencyId = x.CurrencyId,
                CurrencyCode = x.CurrencyCode,
                ListingPrice = x.ListingPrice,
                ListingCurrencyCode = x.ListingCurrency,
                ListingNegotiable = x.ListingNegotiable,
                AgreementDate = x.StartDate,
                TransactionDate = x.CompletedOn,
                CreatedAtUtc = x.CreatedAtUtc,
                IsSeller = isSeller,
                IsBuyer = isBuyer,
                CanEdit = manage && draft,
                CanActivate = canActivate,
                CanComplete = manage && active && coherent,
                CanTerminate = manage && (draft || active),
                Property = x.Property,
                Seller = Party(x.S.Id, x.S.Firstname, x.S.Lastname, x.S.IsVerified, x.S.ProfileImageUrl, x.S.CreatedAtUtc, x.S.Phone, x.S.Email),
                Buyer = Party(x.B.Id, x.B.Firstname, x.B.Lastname, x.B.IsVerified, x.B.ProfileImageUrl, x.B.CreatedAtUtc, x.B.Phone, x.B.Email),
                DocumentNumber = ContractDocumentNumber.For(ContractType.Sale, x.Id),
            };
        }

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
