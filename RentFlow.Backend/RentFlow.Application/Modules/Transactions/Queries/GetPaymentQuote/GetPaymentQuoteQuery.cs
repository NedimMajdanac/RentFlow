using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Transactions.Common;

namespace RentFlow.Application.Modules.Transactions.Queries.GetPaymentQuote;

public sealed class GetPaymentQuoteQuery : IRequest<PaymentQuoteDto>
{
    public int ContractId { get; init; }
    public decimal Amount { get; init; }            
    public int? PaidCurrencyId { get; init; }      
    public DateOnly? PaymentDate { get; init; }     
}

public sealed class PaymentQuoteDto
{
    public required decimal OriginalAmount { get; init; }
    public required string OriginalCurrencyCode { get; init; }
    public required decimal PaidAmount { get; init; }
    public required string PaidCurrencyCode { get; init; }
    public required decimal AppliedRate { get; init; }
    public required bool SameCurrency { get; init; }
    public required DateTime? RateValidFromUtc { get; init; }
    public required string BaseCurrencyCode { get; init; }
    public required decimal OriginalRateToBase { get; init; }
    public required decimal PaidRateToBase { get; init; }

    /// <summary>The conversion in plain steps (the same text the transaction will show later).</summary>
    public required List<string> Steps { get; init; }
}

public sealed class GetPaymentQuoteQueryValidator : AbstractValidator<GetPaymentQuoteQuery>
{
    public GetPaymentQuoteQueryValidator()
    {
        RuleFor(x => x.ContractId).GreaterThan(0);
        RuleFor(x => x.PaidCurrencyId).GreaterThan(0).When(x => x.PaidCurrencyId.HasValue);
        RuleFor(x => x.Amount).GreaterThan(0).LessThanOrEqualTo(TransactionRules.MaxAmount)
            .PrecisionScale(18, 2, false).WithMessage("Najviše dvije decimale.");
    }
}