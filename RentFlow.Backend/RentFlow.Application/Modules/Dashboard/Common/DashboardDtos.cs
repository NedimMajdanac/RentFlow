using RentFlow.Application.Modules.Contracts.Documents;
using RentFlow.Application.Modules.Ledger.Common;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Dashboard.Common;

public sealed class PropertyStatusCountsDto
{
    public required int Total { get; init; }
    /// <summary>No listing that is still open: the property is free.</summary>
    public required int Free { get; init; }
    public required int Draft { get; init; }
    public required int Active { get; init; }
    public required int Reserved { get; init; }
    public required int Rented { get; init; }
    public required int Sold { get; init; }
}

public sealed class ListingStatusCountsDto
{
    public required int Total { get; init; }
    public required int Draft { get; init; }
    public required int Active { get; init; }
    public required int Reserved { get; init; }
    public required int Rented { get; init; }
    public required int Sold { get; init; }
    public required int Closed { get; init; }
}

public sealed class RequestStatusCountsDto
{
    public required int Total { get; init; }
    public required int Pending { get; init; }
    public required int Accepted { get; init; }
    public required int Rejected { get; init; }
    public required int Cancelled { get; init; }
}

public sealed class DashboardMoneyDto
{
    public required string CurrencyCode { get; init; }
    public required decimal Amount { get; init; }
}

/// <summary>Installments that were due before today and are not covered. Amounts per currency, never added together.</summary>
public sealed class DashboardOverdueDto
{
    public required int Count { get; init; }
    public required List<DashboardMoneyDto> Amounts { get; init; }
}

public sealed class DashboardNextDueDto
{
    public required int ContractId { get; init; }
    public required string PropertyTitle { get; init; }
    public required DateOnly DueDate { get; init; }
    public required decimal Remaining { get; init; }
    public required string CurrencyCode { get; init; }
    public required bool IsOverdue { get; init; }
}

/// <summary>A pending request. PersonName is the requester (owner's view) or the owner (requester's view).</summary>
public sealed class DashboardRequestDto
{
    public required int Id { get; init; }
    public required int ListingId { get; init; }
    public required string ListingTitle { get; init; }
    public required ListingType ListingType { get; init; }
    public required string PersonName { get; init; }
    public required DateTime CreatedAtUtc { get; init; }
    public required DateOnly? DesiredStartDate { get; init; }
    public required DateOnly? DesiredEndDate { get; init; }
}

/// <summary>An active rental agreement or a signed sale. No contact data.</summary>
public sealed class DashboardAgreementDto
{
    public required int Id { get; init; }
    public required ContractType ContractType { get; init; }
    public required ContractStatus Status { get; init; }
    public required string PropertyTitle { get; init; }
    public required string OtherPartyName { get; init; }
    public required DateOnly StartDate { get; init; }
    public required DateOnly? EndDate { get; init; }
    public required decimal Amount { get; init; }
    public required string CurrencyCode { get; init; }
    public required bool EndsSoon { get; init; }

    public string DocumentNumber => ContractDocumentNumber.For(ContractType, Id);
}

public sealed class DashboardOwnerDto
{
    public required PropertyStatusCountsDto Properties { get; init; }
    public required ListingStatusCountsDto Listings { get; init; }
    public required int ViewsLast30Days { get; init; }

    public required int PendingRequests { get; init; }
    public required List<DashboardRequestDto> PendingRequestItems { get; init; }

    public required int ActiveAgreements { get; init; }
    public required int DraftAgreements { get; init; }
    public required int EndingSoon { get; init; }
    public required List<DashboardAgreementDto> AgreementItems { get; init; }

    /// <summary>Payments announced by the other side that wait for the owner to confirm them.</summary>
    public required int PaymentsToConfirm { get; init; }

    /// <summary>What the tenants of the owner's rentals still owe for installments that were due.</summary>
    public required DashboardOverdueDto Overdue { get; init; }
}

public sealed class DashboardParticipantDto
{
    public required RequestStatusCountsDto Requests { get; init; }
    public required List<DashboardRequestDto> PendingRequestItems { get; init; }

    public required int ActiveAgreements { get; init; }
    public required int DraftAgreements { get; init; }
    public required int EndingSoon { get; init; }
    public required List<DashboardAgreementDto> AgreementItems { get; init; }

    /// <summary>Payments the person announced that the owner has not confirmed yet.</summary>
    public required int PaymentsAnnounced { get; init; }

    /// <summary>What the person still owes for installments that were due.</summary>
    public required DashboardOverdueDto Overdue { get; init; }
    public required DashboardNextDueDto? NextDue { get; init; }
}

public sealed class DashboardFinanceDto
{
    public required DateOnly MonthStart { get; init; }
    public required List<LedgerCurrencyTotalDto> ThisMonth { get; init; }
    public required List<LedgerCurrencyTotalDto> AllTime { get; init; }
}

public sealed class DashboardDto
{
    public required string FirstName { get; init; }
    public required DateOnly Today { get; init; }
    public required bool IsOwner { get; init; }
    public required bool IsParticipant { get; init; }
    public required bool IsAdmin { get; init; }
    public required DashboardOwnerDto? Owner { get; init; }
    public required DashboardParticipantDto? Participant { get; init; }
    public required DashboardFinanceDto Finance { get; init; }
}