using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Transactions.Common;

namespace RentFlow.Application.Modules.Transactions.Queries.GetTransactionConversion;

public sealed record GetTransactionConversionQuery(int TransactionId) : IRequest<TransactionConversionDto>;

public sealed class TransactionConversionDto
{
    public required int TransactionId { get; init; }
    public required int ContractId { get; init; }
    public required bool Converted { get; init; }              
    public required string BaseCurrencyCode { get; init; }
    public required decimal OriginalAmount { get; init; }
    public required string OriginalCurrencyCode { get; init; }
    public required decimal OriginalRateToBase { get; init; }
    public required decimal PaidAmount { get; init; }
    public required string PaidCurrencyCode { get; init; }
    public required decimal PaidRateToBase { get; init; }
    public required decimal AppliedRate { get; init; }

    public required DateOnly RateDate { get; init; }           
    public required DateTime? RateValidFromUtc { get; init; }  
    public required int? ExchangeRateId { get; init; }         
    public required int RuleVersion { get; init; }

    public required string Formula { get; init; }
    public required List<string> Steps { get; init; }

    /// <summary>True when the stored amount follows from the stored rates and rules.</summary>
    public required bool Verified { get; init; }
    public required decimal? RecalculatedAmount { get; init; }
    public required List<string> Problems { get; init; }
}