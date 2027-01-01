using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Dashboard.Common;
using RentFlow.Application.Modules.Ledger.Common;
using RentFlow.Application.Modules.Ledger.Queries.GetLedgerSummary;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Dashboard.Queries.GetDashboard;

/// <summary>The dashboard of the current user. There is no user id in the request: the answer is always about the person who asks.</summary>
public sealed record GetDashboardQuery : IRequest<DashboardDto>;
