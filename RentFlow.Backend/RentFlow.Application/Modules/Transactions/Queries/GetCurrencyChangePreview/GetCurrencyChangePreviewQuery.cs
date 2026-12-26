using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Transactions.Common;
using RentFlow.Application.Modules.Transactions.Queries.GetPaymentQuote;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Transactions.Queries.GetCurrencyChangePreview;

public sealed class GetCurrencyChangePreviewQuery : IRequest<CurrencyChangePreviewDto>
{
    public int TransactionId { get; init; }     // set by the controller from the route
    public int PaidCurrencyId { get; init; }
}

public sealed class CurrentConversionDto
{
    public required int PaidCurrencyId { get; init; }
    public required string PaidCurrencyCode { get; init; }
    public required decimal PaidAmount { get; init; }
    public required decimal AppliedRate { get; init; }
}

public sealed class CurrencyChangePreviewDto
{
    /// <summary>The payment is pending, so its currency can still be changed.</summary>
    public required bool CanChange { get; init; }
    public required string? CannotChangeReason { get; init; }

    /// <summary>What the payment is now.</summary>
    public required CurrentConversionDto Current { get; init; }

    /// <summary>True when the selected currency differs from the current one.</summary>
    public required bool IsChange { get; init; }

    /// <summary>What the payment would become (the same fields and steps as the preview of a new payment). Nothing is saved.</summary>
    public required PaymentQuoteDto? Proposed { get; init; }
}

public sealed class GetCurrencyChangePreviewQueryValidator : AbstractValidator<GetCurrencyChangePreviewQuery>
{
    public GetCurrencyChangePreviewQueryValidator()
    {
        RuleFor(x => x.TransactionId).GreaterThan(0);
        RuleFor(x => x.PaidCurrencyId).GreaterThan(0);
    }
}