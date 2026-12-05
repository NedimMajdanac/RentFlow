using RentFlow.Application.Modules.Contracts.Common;
using RentFlow.Application.Modules.Listings.Common;
using RentFlow.Application.Modules.Properties.Common;
using RentFlow.Application.Modules.Requests.Common;
using RentFlow.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace RentFlow.Application.Modules.Requests.Queries.GetRequestById
{
    public sealed class GetRequestByIdQueryHandler(IAppDbContext ctx, IAppCurrentUser currentUser, TimeProvider time)
    : IRequestHandler<GetRequestByIdQuery, GetRequestByIdQueryDto>
    {
        public async Task<GetRequestByIdQueryDto> Handle(GetRequestByIdQuery query, CancellationToken ct)
        {
            var userId = currentUser.UserId;
            var isAdmin = currentUser.IsAdmin;

            var x = await ctx.Requests.AsNoTracking()
                .Where(r => r.Id == query.Id && !r.IsDeleted
                         && (r.RequesterId == userId || r.Listing.Property.OwnerId == userId || isAdmin))
                .Select(r => new
                {
                    r.Id,
                    r.Status,
                    r.Message,
                    r.DesiredStartDate,
                    r.DesiredEndDate,
                    r.CreatedAtUtc,
                    r.RespondedAtUtc,
                    r.ResponseNote,
                    r.RequesterId,
                    RequesterEnabled = r.Requester.IsEnabled,
                    OwnerId = r.Listing.Property.OwnerId,
                    LiveContract = ctx.Contracts
                        .Where(c => c.RequestId == r.Id && !c.IsDeleted
                                 && (c.Status == ContractStatus.Draft || c.Status == ContractStatus.Active))
                        .Select(c => new { c.Id, c.Status })
                        .FirstOrDefault(),
                    HasAnyContract = ctx.Contracts.Any(c => c.RequestId == r.Id && !c.IsDeleted && c.Status != ContractStatus.Terminated),
                    Listing = new RequestListingDto
                    {
                        Id = r.Listing.Id,
                        PropertyId = r.Listing.PropertyId,
                        Title = r.Listing.Title,
                        ListingType = r.Listing.ListingType,
                        Status = r.Listing.Status,
                        Price = r.Listing.Price,
                        CurrencyCode = r.Listing.Currency.Code,   
                        PropertyType = r.Listing.Property.PropertyType,
                        CityName = r.Listing.Property.City.Name,
                        MainImageUrl = r.Listing.Property.Images
                            .Where(i => !i.IsDeleted)
                            .OrderByDescending(i => i.IsMain).ThenBy(i => i.SortOrder)
                            .Select(i => i.Url).FirstOrDefault()
                    },
                    R = new
                    {
                        r.Requester.Id,
                        r.Requester.Firstname,
                        r.Requester.Lastname,
                        r.Requester.IsVerified,
                        r.Requester.ProfileImageUrl,
                        r.Requester.CreatedAtUtc,
                        r.Requester.Phone,
                        r.Requester.Email
                    },
                    O = new
                    {
                        r.Listing.Property.Owner.Id,
                        r.Listing.Property.Owner.Firstname,
                        r.Listing.Property.Owner.Lastname,
                        r.Listing.Property.Owner.IsVerified,
                        r.Listing.Property.Owner.ProfileImageUrl,
                        r.Listing.Property.Owner.CreatedAtUtc,
                        r.Listing.Property.Owner.Phone,
                        r.Listing.Property.Owner.Email
                    }
                })
                .FirstOrDefaultAsync(ct)
                ?? throw Problems.NotFound("Zahtjev nije pronađen.");

            var isRequester = x.RequesterId == userId;
            var isOwner = x.OwnerId == userId;
            var canRespond = (isOwner || isAdmin) && !isRequester && x.Status == RequestStatus.Pending;

            string? blocked = null;
            if (canRespond)
            {
                var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);

                if (!x.RequesterEnabled)
                    blocked = "Račun podnosioca zahtjeva je onemogućen.";
                else if (!ListingStatusRules.AcceptsRequests(x.Listing.Status))
                    blocked = "Oglas trenutno nije aktivan.";
                else if (RequestPeriodRules.StartHasPassed(x.Listing.ListingType, x.DesiredStartDate, today))
                    blocked = "Željeni početak najma je prošao.";
                else
                    blocked = await ctx.FindContractConflictAsync(
                        x.Listing.PropertyId, ContractTypes.For(x.Listing.ListingType),
                        x.DesiredStartDate, x.DesiredEndDate, excludeContractId: 0, ct);
            }

            var showContact = x.Status == RequestStatus.Accepted && (isRequester || isOwner || isAdmin);

            return new GetRequestByIdQueryDto
            {
                Id = x.Id,
                Status = x.Status,
                Message = x.Message,
                DesiredStartDate = x.DesiredStartDate,
                DesiredEndDate = x.DesiredEndDate,
                CreatedAtUtc = x.CreatedAtUtc,
                RespondedAtUtc = x.RespondedAtUtc,
                ResponseNote = x.ResponseNote,
                IsRequester = isRequester,
                IsOwner = isOwner,
                CanCancel = (isRequester || isAdmin)
                            && RequestStatusRules.CanBeCancelled(x.Status, x.Listing.Status, x.LiveContract?.Status),
                CanRespond = canRespond,
                CanAccept = canRespond && blocked is null,
                AcceptBlockedReason = blocked,
                ContractId = x.LiveContract?.Id,
                Listing = x.Listing,
                Requester = Party(x.R.Id, x.R.Firstname, x.R.Lastname, x.R.IsVerified, x.R.ProfileImageUrl,
                                  x.R.CreatedAtUtc, x.R.Phone, x.R.Email, showContact),
                Owner = Party(x.O.Id, x.O.Firstname, x.O.Lastname, x.O.IsVerified, x.O.ProfileImageUrl,
                              x.O.CreatedAtUtc, x.O.Phone, x.O.Email, showContact),
                CanCreateContract = (isOwner || isAdmin) && !isRequester
                    && x.Status == RequestStatus.Accepted
                    && x.Listing.ListingType == ListingType.Rent
                    && x.Listing.Status == ListingStatus.Reserved
                    && !x.HasAnyContract,
                CanCreateSale = (isOwner || isAdmin) && !isRequester
                    && x.Status == RequestStatus.Accepted
                    && x.Listing.ListingType == ListingType.Sale
                    && x.Listing.Status == ListingStatus.Reserved
                    && !x.HasAnyContract,
            };
        }

        private static RequestPartyDto Party(int id, string first, string last, bool verified, string? image,
            DateTime since, string? phone, string email, bool showContact) => new()
            {
                Id = id,
                Name = $"{first} {last}".Trim(),
                IsVerified = verified,
                ProfileImageUrl = image,
                MemberSinceUtc = since,
                Contact = showContact ? new RequestContactDto { Phone = phone, Email = email } : null
            };
    }
}
