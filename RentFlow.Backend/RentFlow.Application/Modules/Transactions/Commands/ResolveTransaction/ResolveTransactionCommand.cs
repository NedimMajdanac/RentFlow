using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Transactions.Common;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Transactions.Commands.ResolveTransaction;

public sealed record ResolveTransactionCommand(int TransactionId, TransactionAction Action, string? Note = null)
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
    }
}