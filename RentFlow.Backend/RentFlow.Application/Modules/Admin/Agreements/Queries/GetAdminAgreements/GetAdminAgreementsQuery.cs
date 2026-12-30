using FluentValidation;
using MediatR;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Admin.Common;
using RentFlow.Application.Modules.Contracts.Documents;
using RentFlow.Application.Modules.Ledger.Common;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Admin.Agreements.Queries.GetAdminAgreements;

public sealed record GetAdminAgreementsQuery : IRequest<PageResult<GetAdminAgreementsQueryDto>>
{
    public ContractStatus? Status { get; init; }

    /// <summary>Filters by the start of a rental or the day a sale was agreed.</summary>
    public DateOnly? From { get; init; }
    public DateOnly? To { get; init; }

    /// <summary>One agreement only (the link from a transaction).</summary>
    public int? ContractId { get; init; }

    public int PageNumber { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}

/// <summary>A rental agreement or a sale record. No contact data of the people involved.</summary>
public sealed class GetAdminAgreementsQueryDto
{
    public required int Id { get; init; }
    public required ContractType ContractType { get; init; }     
    public required ContractStatus Status { get; init; }
    public required DateOnly StartDate { get; init; }          
    public required DateOnly? EndDate { get; init; }             
    public required DateOnly? CompletedOn { get; init; }         
    public required decimal Amount { get; init; }               
    public required string CurrencyCode { get; init; }
    public required decimal? Deposit { get; init; }
    public required int PropertyId { get; init; }
    public required string PropertyTitle { get; init; }
    public required string CityName { get; init; }

    /// <summary>The landlord (rental) or the seller (sale).</summary>
    public required int FirstPartyId { get; init; }
    public required string FirstPartyName { get; init; }

    /// <summary>The tenant (rental) or the buyer (sale).</summary>
    public required int SecondPartyId { get; init; }
    public required string SecondPartyName { get; init; }

    public required DateTime CreatedAtUtc { get; init; }

    /// <summary>The related financial records (every status), the same ones the transactions view shows for this agreement.</summary>
    public required int PaymentCount { get; init; }
    public required int RefundCount { get; init; }

    public string DocumentNumber => ContractDocumentNumber.For(ContractType, Id);
}

public sealed class GetAdminAgreementsQueryValidator : AbstractValidator<GetAdminAgreementsQuery>
{
    public GetAdminAgreementsQueryValidator()
    {
        RuleFor(x => x.Status).IsInEnum().When(x => x.Status.HasValue);
        RuleFor(x => x.ContractId).GreaterThan(0).When(x => x.ContractId.HasValue);
        RuleFor(x => x.To)
            .Must((x, _) => LedgerRules.ValidateRange(x.From, x.To) is null)
            .WithMessage("Krajnji datum ne može biti prije početnog.");
        RuleFor(x => x.PageNumber).InclusiveBetween(1, AdminPaging.MaxPageNumber);
        RuleFor(x => x.PageSize).InclusiveBetween(1, AdminPaging.MaxPageSize);
    }
}