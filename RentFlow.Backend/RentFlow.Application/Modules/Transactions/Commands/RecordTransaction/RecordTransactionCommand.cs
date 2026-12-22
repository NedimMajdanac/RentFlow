using FluentValidation;
using MediatR;
using RentFlow.Application.Modules.Transactions.Common;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Transactions.Commands.RecordTransaction;

public sealed record RecordTransactionCommand : IRequest<RecordTransactionCommandDto>
{
    public int ContractId { get; init; }
    public TransactionPurpose Purpose { get; init; }
    public int? InstallmentId { get; init; }           

    /// <summary>The amount in the currency of the contract.</summary>
    public decimal Amount { get; init; }

    /// <summary>The currency the money was actually paid in; the contract currency when left out.</summary>
    public int? PaidCurrencyId { get; init; }

    public DateOnly PaymentDate { get; init; }
    public PaymentMethod Method { get; init; }

    /// <summary>Completed or Pending. Left out: Completed for the receiver, Pending for the payer (who can only announce).</summary>
    public TransactionStatus? Status { get; init; }

    public string? Note { get; init; }

    /// <summary>A GUID made by the client for each open form: a retry with the same key returns the same transaction.</summary>
    public string? IdempotencyKey { get; init; }
    /// <summary>The amount the person saw in the preview. If the conversion has changed since (a new rate), the payment is not recorded (409).</summary>
    public decimal? ExpectedPaidAmount { get; init; }
}

public sealed class RecordTransactionCommandDto
{
    public required int Id { get; init; }
    public required TransactionStatus Status { get; init; }
    public required decimal PaidAmount { get; init; }
    public required string PaidCurrencyCode { get; init; }
    public required decimal AppliedRate { get; init; }
    public required InstallmentStatus? InstallmentStatus { get; init; }

    /// <summary>True when this answer is a repeat of an earlier identical request (same idempotency key).</summary>
    public required bool AlreadyRecorded { get; init; }
}

public sealed class RecordTransactionCommandValidator : AbstractValidator<RecordTransactionCommand>
{
    public RecordTransactionCommandValidator()
    {
        RuleFor(x => x.ContractId).GreaterThan(0);
        RuleFor(x => x.Purpose).IsInEnum();
        RuleFor(x => x.Method).IsInEnum();
        RuleFor(x => x.Status).IsInEnum().When(x => x.Status.HasValue);
        RuleFor(x => x.InstallmentId).GreaterThan(0).When(x => x.InstallmentId.HasValue);
        RuleFor(x => x.PaidCurrencyId).GreaterThan(0).When(x => x.PaidCurrencyId.HasValue);
        RuleFor(x => x.PaymentDate).NotEmpty().WithMessage("Unesite datum uplate.");
        RuleFor(x => x.Note).MaximumLength(TransactionRules.MaxNoteLength);
        RuleFor(x => x.IdempotencyKey).MaximumLength(64);
        RuleFor(x => x.ExpectedPaidAmount).GreaterThan(0).When(x => x.ExpectedPaidAmount.HasValue);
    }
}