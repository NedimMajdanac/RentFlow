using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Contracts.Documents;
using RentFlow.Application.Modules.Transactions.Common;
using RentFlow.Domain.Entities;
using RentFlow.Domain.Entities.Finance;

namespace RentFlow.Application.Modules.Transactions.Commands.ChangeTransactionCurrency;

public sealed record ChangeTransactionCurrencyCommand : IRequest<ChangeTransactionCurrencyCommandDto>
{
    public int TransactionId { get; init; }     // set by the controller from the route
    public int PaidCurrencyId { get; init; }

    /// <summary>The amount the person saw in the preview. If the conversion has changed since, the change is refused (409).</summary>
    public decimal? ExpectedPaidAmount { get; init; }

    public string? Note { get; init; }
}

public sealed class ChangeTransactionCurrencyCommandDto
{
    public required int TransactionId { get; init; }
    public required string PreviousCurrencyCode { get; init; }
    public required decimal PreviousPaidAmount { get; init; }
    public required decimal PreviousAppliedRate { get; init; }
    public required string CurrencyCode { get; init; }
    public required decimal PaidAmount { get; init; }
    public required decimal AppliedRate { get; init; }
    public required DateTime ChangedAtUtc { get; init; }
}

public sealed class ChangeTransactionCurrencyCommandValidator : AbstractValidator<ChangeTransactionCurrencyCommand>
{
    public ChangeTransactionCurrencyCommandValidator()
    {
        RuleFor(x => x.TransactionId).GreaterThan(0);
        RuleFor(x => x.PaidCurrencyId).GreaterThan(0);
        RuleFor(x => x.ExpectedPaidAmount).GreaterThan(0).When(x => x.ExpectedPaidAmount.HasValue);
        RuleFor(x => x.Note).MaximumLength(TransactionRules.MaxNoteLength);
    }
}