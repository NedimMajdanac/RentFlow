using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Transactions.Common;

namespace RentFlow.Application.Modules.Refunds.Queries.GetRefundQuote;

public sealed class GetRefundQuoteQuery : IRequest<RefundQuoteDto>
{
    public int TransactionId { get; init; }
    public decimal Amount { get; init; }            // in the currency of the payment
    public int? RefundCurrencyId { get; init; }     // the currency of the payment when left out
    public DateOnly? RefundDate { get; init; }      // today when left out
}

public sealed class RefundQuoteDto
{
    public required decimal Amount { get; init; }
    public required string PaymentCurrencyCode { get; init; }
    public required decimal RefundAmount { get; init; }
    public required string RefundCurrencyCode { get; init; }
    public required decimal AppliedRate { get; init; }
    public required bool SameCurrency { get; init; }
    public required DateTime? RateValidFromUtc { get; init; }
    public required string BaseCurrencyCode { get; init; }
    public required List<string> Steps { get; init; }
}

public sealed class GetRefundQuoteQueryValidator : AbstractValidator<GetRefundQuoteQuery>
{
    public GetRefundQuoteQueryValidator()
    {
        RuleFor(x => x.TransactionId).GreaterThan(0);
        RuleFor(x => x.RefundCurrencyId).GreaterThan(0).When(x => x.RefundCurrencyId.HasValue);
        RuleFor(x => x.Amount).GreaterThan(0).LessThanOrEqualTo(TransactionRules.MaxAmount)
            .PrecisionScale(18, 2, false).WithMessage("Najviše dvije decimale.");
    }
}