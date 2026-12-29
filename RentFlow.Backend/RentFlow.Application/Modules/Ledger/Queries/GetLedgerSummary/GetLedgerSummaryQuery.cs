using RentFlow.Application.Modules.Ledger.Common;
using RentFlow.Application.Modules.Ledger.Queries.GetLedger;

namespace RentFlow.Application.Modules.Ledger.Queries.GetLedgerSummary;

public sealed record GetLedgerSummaryQuery : LedgerFilter, IRequest<LedgerSummaryDto>
{
    /// <summary>Set by the controller, never by the client (see GetLedgerQuery).</summary>
    public bool AllRecords { get; init; }
}

public sealed class GetLedgerSummaryQueryValidator : LedgerFilterValidator<GetLedgerSummaryQuery>;
