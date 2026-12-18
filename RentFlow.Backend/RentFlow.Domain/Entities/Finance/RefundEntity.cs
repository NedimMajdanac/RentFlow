using RentFlow.Domain.Common;
using RentFlow.Domain.Entities.Identity;
using RentFlow.Domain.Enums;

namespace RentFlow.Domain.Entities.Finance;

public class RefundEntity : BaseEntity
{
    public int TransactionId { get; set; }
    public TransactionEntity Transaction { get; set; } = null!;

    public decimal Amount { get; set; }
    public int CurrencyId { get; set; }
    public CurrencyEntity Currency { get; set; } = null!;

    public int? ExchangeRateId { get; set; }
    public ExchangeRateEntity? ExchangeRate { get; set; }
    public decimal AppliedRate { get; set; } = 1m;

    public string? Reason { get; set; }

    public int CreatedById { get; set; }
    public UserEntity CreatedBy { get; set; } = null!;

    public RefundStatus Status { get; set; } = RefundStatus.Pending;

    /// <summary>The day the money was (or is to be) returned.</summary>
    public DateOnly RefundDate { get; set; }

    /// <summary>The refund expressed in the currency the original payment was made in; this is what counts against the refundable amount.</summary>
    public decimal TransactionAmount { get; set; }

    /// <summary>The effect on the obligation, in the currency of the contract (an installment, the deposit or the sale price).</summary>
    public decimal ContractAmount { get; set; }

    public string BaseCurrencyCode { get; set; } = "BAM";
    public decimal SourceRateToBase { get; set; } = 1m;
    public decimal RefundRateToBase { get; set; } = 1m;
    public DateTime? RateValidFromUtc { get; set; }
    public int RoundingRuleVersion { get; set; } = 1;

    /// <summary>Who confirmed or rejected the refund (null while it is pending) and when it was completed.</summary>
    public int? ResolvedById { get; set; }
    public UserEntity? ResolvedBy { get; set; }
    public string? ResolutionNote { get; set; }
    public DateTime? ExecutedAtUtc { get; set; }

    /// <summary>A retry with the same key returns the same refund instead of recording a second one.</summary>
    public string? IdempotencyKey { get; set; }
}
