using FluentValidation;
using MediatR;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Admin.Common;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Admin.Requests.Queries.GetAdminRequests;

public sealed record GetAdminRequestsQuery : IRequest<PageResult<GetAdminRequestsQueryDto>>
{
    public RequestStatus? Status { get; init; }
    public int PageNumber { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}

/// <summary>A rental or purchase request (by ListingType). No contact data of the people involved.</summary>
public sealed class GetAdminRequestsQueryDto
{
    public required int Id { get; init; }
    public required RequestStatus Status { get; init; }
    public required ListingType ListingType { get; init; }     
    public required string? Message { get; init; }
    public required DateOnly? DesiredStartDate { get; init; }
    public required DateOnly? DesiredEndDate { get; init; }
    public required DateTime CreatedAtUtc { get; init; }
    public required DateTime? RespondedAtUtc { get; init; }
    public required string? ResponseNote { get; init; }

    public required int ListingId { get; init; }
    public required string ListingTitle { get; init; }
    public required ListingStatus ListingStatus { get; init; }
    public required int RequesterId { get; init; }
    public required string RequesterName { get; init; }
    public required int OwnerId { get; init; }
    public required string OwnerName { get; init; }

    public required bool CanReject { get; init; }
    public required bool CanCancel { get; init; }
}

public sealed class GetAdminRequestsQueryValidator : AbstractValidator<GetAdminRequestsQuery>
{
    public GetAdminRequestsQueryValidator()
    {
        RuleFor(x => x.Status).IsInEnum().When(x => x.Status.HasValue);
        RuleFor(x => x.PageNumber).InclusiveBetween(1, AdminPaging.MaxPageNumber);
        RuleFor(x => x.PageSize).InclusiveBetween(1, AdminPaging.MaxPageSize);
    }
}