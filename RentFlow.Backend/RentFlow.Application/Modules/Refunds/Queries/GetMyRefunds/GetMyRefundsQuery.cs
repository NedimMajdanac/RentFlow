using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Refunds.Common;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Refunds.Queries.GetMyRefunds;

/// <summary>Which side of the refund the current user is on.</summary>
public enum RefundRole { Any, Issued, Received }

public sealed class GetMyRefundsQuery : IRequest<PageResult<RefundItemDto>>
{
    public RefundStatus? Status { get; init; }
    public RefundRole Role { get; init; } = RefundRole.Any;
    public int? TransactionId { get; init; }
    public int? ContractId { get; init; }
    public DateOnly? From { get; init; }
    public DateOnly? To { get; init; }
    public int PageNumber { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}

public sealed class GetMyRefundsQueryValidator : AbstractValidator<GetMyRefundsQuery>
{
    public GetMyRefundsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 50);
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.Role).IsInEnum();
        RuleFor(x => x.To).GreaterThanOrEqualTo(x => x.From!.Value)
            .When(x => x.From.HasValue && x.To.HasValue)
            .WithMessage("Krajnji datum ne može biti prije početnog.");
    }
}