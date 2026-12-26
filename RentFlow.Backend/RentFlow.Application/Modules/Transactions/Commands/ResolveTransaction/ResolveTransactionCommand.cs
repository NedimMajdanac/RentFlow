using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Transactions.Common;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Transactions.Commands.ResolveTransaction;

public sealed record ResolveTransactionCommand(
    int TransactionId, TransactionAction Action, string? Note = null,
    decimal? ExpectedPaidAmount = null, int? ExpectedPaidCurrencyId = null)
    : IRequest<ResolveTransactionCommandDto>;

public sealed class ResolveTransactionCommandDto
{
    public required TransactionStatus Status { get; init; }
    public required InstallmentStatus? InstallmentStatus { get; init; }
    public required DateTime? ExecutedAtUtc { get; init; }
}

public sealed class ResolveTransactionCommandValidator : AbstractValidator<ResolveTransactionCommand>
{
    public ResolveTransactionCommandValidator()
    {
        RuleFor(x => x.TransactionId).GreaterThan(0);
        RuleFor(x => x.Action).IsInEnum();
        RuleFor(x => x.Note).MaximumLength(TransactionRules.MaxNoteLength);
        RuleFor(x => x.ExpectedPaidAmount).GreaterThan(0).When(x => x.ExpectedPaidAmount.HasValue);
        RuleFor(x => x.ExpectedPaidCurrencyId).GreaterThan(0).When(x => x.ExpectedPaidCurrencyId.HasValue);
    }
}