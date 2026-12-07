using RentFlow.Application.Modules.Contracts.Documents;
using RentFlow.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace RentFlow.Application.Modules.Contracts.Queries.GetContractPdf
{
    public sealed class GetContractPdfQueryHandler(
    IAppDbContext ctx, IAppCurrentUser currentUser, IContractPdfGenerator generator, TimeProvider time)
    : IRequestHandler<GetContractPdfQuery, ContractPdfFile>
    {
        public async Task<ContractPdfFile> Handle(GetContractPdfQuery query, CancellationToken ct)
        {
            var userId = currentUser.UserId;
            var isAdmin = currentUser.IsAdmin;

            var x = await ctx.Contracts.AsNoTracking()
                .Where(c => c.Id == query.ContractId && !c.IsDeleted
                         && (query.ExpectedType == null || c.ContractType == query.ExpectedType)
                         && (c.SellerOrLandlordId == userId || c.BuyerOrTenantId == userId || isAdmin))
                .Select(c => new
                {
                    c.Id,
                    c.ContractType,
                    c.Status,
                    c.StartDate,
                    c.EndDate,
                    c.Amount,
                    c.Deposit,
                    c.CompletedOn,
                    c.CreatedAtUtc,
                    CurrencyCode = c.Currency.Code,   
                    P = new
                    {
                        c.Request.Listing.Property.Address,
                        CityName = c.Request.Listing.Property.City.Name,
                        c.Request.Listing.Property.PropertyType,
                        c.Request.Listing.Property.AreaM2,
                        c.Request.Listing.Property.PlotAreaM2,
                        c.Request.Listing.Property.Rooms,
                        c.Request.Listing.Property.Bathrooms,
                        c.Request.Listing.Property.Floor,
                        c.Request.Listing.Property.TotalFloors,
                        c.Request.Listing.Property.YearBuilt,
                        c.Request.Listing.Property.FurnishedStatus,
                        c.Request.Listing.Property.Condition
                    },
                    First = new
                    {
                        c.SellerOrLandlord.Firstname,
                        c.SellerOrLandlord.Lastname,
                        c.SellerOrLandlord.Email,
                        c.SellerOrLandlord.Phone,
                        c.SellerOrLandlord.Address,
                        c.SellerOrLandlord.City
                    },
                    Second = new
                    {
                        c.BuyerOrTenant.Firstname,
                        c.BuyerOrTenant.Lastname,
                        c.BuyerOrTenant.Email,
                        c.BuyerOrTenant.Phone,
                        c.BuyerOrTenant.Address,
                        c.BuyerOrTenant.City
                    }
                })
                .FirstOrDefaultAsync(ct)
                ?? throw Problems.NotFound("Ugovor nije pronađen.");

            var number = ContractDocumentNumber.For(x.ContractType, x.Id);

            var document = new ContractDocument
            {
                Type = x.ContractType,
                Number = number,
                Status = x.Status,
                GeneratedAtUtc = time.GetUtcNow().UtcDateTime,
                DraftedOn = DateOnly.FromDateTime(x.CreatedAtUtc),
                Place = x.P.CityName,
                FirstParty = new ContractPartyInfo
                {
                    Name = $"{x.First.Firstname} {x.First.Lastname}".Trim(),
                    Email = x.First.Email,
                    Phone = x.First.Phone,
                    Address = x.First.Address,
                    City = x.First.City
                },
                SecondParty = new ContractPartyInfo
                {
                    Name = $"{x.Second.Firstname} {x.Second.Lastname}".Trim(),
                    Email = x.Second.Email,
                    Phone = x.Second.Phone,
                    Address = x.Second.Address,
                    City = x.Second.City
                },
                Property = new ContractPropertyInfo
                {
                    PropertyType = x.P.PropertyType,
                    Address = x.P.Address,
                    CityName = x.P.CityName,
                    AreaM2 = x.P.AreaM2,
                    PlotAreaM2 = x.P.PlotAreaM2,
                    Rooms = x.P.Rooms,
                    Bathrooms = x.P.Bathrooms,
                    Floor = x.P.Floor,
                    TotalFloors = x.P.TotalFloors,
                    YearBuilt = x.P.YearBuilt,
                    FurnishedStatus = x.P.FurnishedStatus,
                    Condition = x.P.Condition
                },
                StartDate = x.StartDate,
                EndDate = x.EndDate,
                Amount = x.Amount,
                CurrencyCode = x.CurrencyCode,
                Deposit = x.Deposit,
                CompletedOn = x.CompletedOn
            };

            var content = await Task.Run(() => generator.Generate(document), ct);

            var kind = x.ContractType == ContractType.Rent ? "ugovor-o-najmu" : "ugovor-o-kupoprodaji";
            return new ContractPdfFile
            {
                FileName = $"{kind}-{number}.pdf",
                ContentType = "application/pdf",
                Content = content
            };
        }
    }
}
