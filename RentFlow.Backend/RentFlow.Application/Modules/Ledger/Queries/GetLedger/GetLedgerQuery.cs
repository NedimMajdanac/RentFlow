using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Ledger.Common;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Ledger.Queries.GetLedger;

public sealed record GetLedgerQuery : LedgerFilter, IRequest<PageResult<LedgerEntryDto>>
{
    public LedgerOrder Order { get; init; } = LedgerOrder.Newest;
    public int PageNumber { get; init; } = 1;
    public int PageSize { get; init; } = 10;

    /// <summary>
    /// All records of everybody (admin only). It is never taken from the client: the controller sets it, and the
    /// handler refuses it for anybody who is not an admin.
    /// </summary>
    public bool AllRecords { get; init; }
}

/// <summary>The rules of the filters, shared by the list and by the totals.</summary>
public abstract class LedgerFilterValidator<T> : AbstractValidator<T> where T : LedgerFilter
{
    protected LedgerFilterValidator()
    {
        RuleFor(x => x.Kind).IsInEnum();
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.Purpose).IsInEnum();
        RuleFor(x => x.Direction).IsInEnum();
        RuleFor(x => x.ContractType).IsInEnum();
        RuleFor(x => x.ContractId).GreaterThan(0).When(x => x.ContractId.HasValue);
        RuleFor(x => x.CurrencyId).GreaterThan(0).When(x => x.CurrencyId.HasValue);
        RuleFor(x => x.TransactionId).GreaterThan(0).When(x => x.TransactionId.HasValue);
        RuleFor(x => x.To)
            .Must((x, _) => LedgerRules.ValidateRange(x.From, x.To) is null)
            .WithMessage("Krajnji datum ne može biti prije početnog.");
    }
}

public sealed class GetLedgerQueryValidator : LedgerFilterValidator<GetLedgerQuery>
{
    public GetLedgerQueryValidator()
    {
        RuleFor(x => x.Order).IsInEnum();
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, LedgerRules.MaxPageSize);
        RuleFor(x => x.PageNumber)
            .Must((x, page) => LedgerRules.ValidateWindow(page, x.PageSize) is null)
            .WithMessage(LedgerRules.WindowMessage);
    }
}