using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Requests.Queries.GetReceivedRequestsSummary;

public sealed record GetReceivedRequestsSummaryQuery(int? PropertyId = null) : IRequest<GetReceivedRequestsSummaryQueryDto>;

public sealed class GetReceivedRequestsSummaryQueryDto
{
    public required int Total { get; init; }
    public required int Pending { get; init; }
    public required int Accepted { get; init; }
    public required int Rejected { get; init; }
    public required int Cancelled { get; init; }
}

public sealed class GetReceivedRequestsSummaryQueryHandler(IAppDbContext ctx, IAppCurrentUser currentUser)
    : IRequestHandler<GetReceivedRequestsSummaryQuery, GetReceivedRequestsSummaryQueryDto>
{
    public async Task<GetReceivedRequestsSummaryQueryDto> Handle(GetReceivedRequestsSummaryQuery query, CancellationToken ct)
    {
        var requests = ctx.Requests.AsNoTracking()
            .Where(r => !r.IsDeleted && r.Listing.Property.OwnerId == currentUser.UserId);

        if (query.PropertyId is { } propertyId) requests = requests.Where(r => r.Listing.PropertyId == propertyId);

        var counts = await requests
            .GroupBy(r => r.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        int Of(RequestStatus s) => counts.FirstOrDefault(c => c.Status == s)?.Count ?? 0;

        return new GetReceivedRequestsSummaryQueryDto
        {
            Total = counts.Sum(c => c.Count),
            Pending = Of(RequestStatus.Pending),
            Accepted = Of(RequestStatus.Accepted),
            Rejected = Of(RequestStatus.Rejected),
            Cancelled = Of(RequestStatus.Cancelled)
        };
    }
}