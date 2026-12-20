using FluentValidation;
using MediatR;
using RentFlow.Application.Modules.Refunds.Common;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Refunds.Commands.RecordRefund;

public sealed record RecordRefundCommand : IRequest<RecordRefundCommandDto>
{
    public int TransactionId { get; init; }

    /// <summary>The amount to return, in the currency the original payment was made in.</summary>
    public decimal Amount { get; init; }

    /// <summary>The currency the money is returned in; the currency of the payment when left out.</summary>
    public int? RefundCurrencyId { get; init; }

    public DateOnly RefundDate { get; init; }
    public string? Reason { get; init; }

    /// <summary>Completed (money returned, the default) or Pending (announced, money not returned yet).</summary>
    public RefundStatus? Status { get; init; }

    /// <summary>A GUID made by the client for each open form: a retry with the same key returns the same refund.</summary>
    public string? IdempotencyKey { get; init; }
}

public sealed class RecordRefundCommandDto
{
    public required int Id { get; init; }
    public required RefundStatus Status { get; init; }
    public required decimal Amount { get; init; }
    public required string CurrencyCode { get; init; }
    public required decimal AppliedRate { get; init; }

    /// <summary>What can still be refunded for the payment, in its own currency.</summary>
    public required decimal RemainingRefundable { get; init; }
    public required string PaymentCurrencyCode { get; init; }
    public required InstallmentStatus? InstallmentStatus { get; init; }

    /// <summary>True when this answer repeats an earlier identical request (same idempotency key).</summary>
    public required bool AlreadyRecorded { get; init; }
}

public sealed class RecordRefundCommandValidator : AbstractValidator<RecordRefundCommand>
{
    public RecordRefundCommandValidator()
    {
        RuleFor(x => x.TransactionId).GreaterThan(0);
        RuleFor(x => x.RefundCurrencyId).GreaterThan(0).When(x => x.RefundCurrencyId.HasValue);
        RuleFor(x => x.Status).IsInEnum().When(x => x.Status.HasValue);
        RuleFor(x => x.RefundDate).NotEmpty().WithMessage("Unesite datum povrata.");
        RuleFor(x => x.Reason).MaximumLength(RefundRules.MaxReasonLength);
        RuleFor(x => x.IdempotencyKey).MaximumLength(64);
    }
}