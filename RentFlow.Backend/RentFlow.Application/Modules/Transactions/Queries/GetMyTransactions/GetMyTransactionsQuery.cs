using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Transactions.Common;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Transactions.Queries.GetMyTransactions;

/// <summary>Which side of the payment the current user is on.</summary>
public enum TransactionRole { Any, Received, Paid }

public sealed class GetMyTransactionsQuery : IRequest<PageResult<TransactionItemDto>>
{
    public TransactionStatus? Status { get; init; }
    public TransactionPurpose? Purpose { get; init; }
    public TransactionRole Role { get; init; } = TransactionRole.Any;
    public int? ContractId { get; init; }
    public DateOnly? From { get; init; }
    public DateOnly? To { get; init; }
    public int PageNumber { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}

public sealed class GetMyTransactionsQueryValidator : AbstractValidator<GetMyTransactionsQuery>
{
    public GetMyTransactionsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 50);
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.Purpose).IsInEnum();
        RuleFor(x => x.Role).IsInEnum();
        RuleFor(x => x.To).GreaterThanOrEqualTo(x => x.From!.Value)
            .When(x => x.From.HasValue && x.To.HasValue)
            .WithMessage("Krajnji datum ne može biti prije početnog.");
    }
}