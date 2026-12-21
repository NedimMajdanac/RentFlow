using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Refunds.Common;
using RentFlow.Application.Modules.Transactions.Common;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Refunds.Commands.ResolveRefund;

public sealed record ResolveRefundCommand(int RefundId, TransactionAction Action, string? Note = null)
    : IRequest<ResolveRefundCommandDto>;

public sealed class ResolveRefundCommandDto
{
    public required RefundStatus Status { get; init; }
    public required InstallmentStatus? InstallmentStatus { get; init; }
    public required DateTime? ExecutedAtUtc { get; init; }
}

public sealed class ResolveRefundCommandValidator : AbstractValidator<ResolveRefundCommand>
{
    public ResolveRefundCommandValidator()
    {
        RuleFor(x => x.RefundId).GreaterThan(0);
        RuleFor(x => x.Action).IsInEnum();
        RuleFor(x => x.Note).MaximumLength(RefundRules.MaxReasonLength);
    }
}