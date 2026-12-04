using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Contracts.Common;
using RentFlow.Application.Modules.Listings.Common;
using RentFlow.Application.Modules.Properties.Common;
using RentFlow.Application.Modules.Requests.Common;
using RentFlow.Domain.Enums;
using System.Timers;

namespace RentFlow.Application.Modules.Requests.Queries.GetRequestById;

public sealed record GetRequestByIdQuery(int Id) : IRequest<GetRequestByIdQueryDto>;

public sealed class GetRequestByIdQueryDto
{
    public required int Id { get; init; }
    public required RequestStatus Status { get; init; }
    public required string? Message { get; init; }
    public required DateOnly? DesiredStartDate { get; init; }
    public required DateOnly? DesiredEndDate { get; init; }
    public required DateTime CreatedAtUtc { get; init; }
    public required DateTime? RespondedAtUtc { get; init; }
    public required string? ResponseNote { get; init; }

    public required bool IsRequester { get; init; }
    public required bool IsOwner { get; init; }
    public required bool CanCancel { get; init; }               
    public required bool CanRespond { get; init; }              
    public required bool CanAccept { get; init; }               
    public required string? AcceptBlockedReason { get; init; }  
    public required int? ContractId { get; init; }

    public required RequestListingDto Listing { get; init; }
    public required RequestPartyDto Requester { get; init; }
    public required RequestPartyDto Owner { get; init; }
    /// <summary>The owner can create a rental contract now (accepted rental request, reserved listing, no contract yet).</summary>
    public required bool CanCreateContract { get; init; }
    /// <summary>The owner can record a sale now (accepted purchase request, reserved listing, no contract yet).</summary>
    public required bool CanCreateSale { get; init; }
}

