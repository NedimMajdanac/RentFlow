using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Listings.Common;
using RentFlow.Application.Modules.Requests.Common;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Requests.Commands.ChangeRequestStatus;

public sealed record ChangeRequestStatusCommand(int RequestId, RequestAction Action, string? Note = null)
    : IRequest<ChangeRequestStatusCommandDto>;

public sealed class ChangeRequestStatusCommandValidator : AbstractValidator<ChangeRequestStatusCommand>
{
    public ChangeRequestStatusCommandValidator()
    {
        RuleFor(x => x.RequestId).GreaterThan(0);
        RuleFor(x => x.Action).IsInEnum();
        RuleFor(x => x.Note).MaximumLength(1000);
    }
}

public sealed class ChangeRequestStatusCommandDto
{
    public required RequestStatus Status { get; init; }
    public required ListingStatus ListingStatus { get; init; }
    public required DateTime? RespondedAtUtc { get; init; }
}

public sealed class ChangeRequestStatusCommandHandler(IAppDbContext ctx, IAppCurrentUser currentUser, IListingLifecycle lifecycle)
    : IRequestHandler<ChangeRequestStatusCommand, ChangeRequestStatusCommandDto>
{
    public async Task<ChangeRequestStatusCommandDto> Handle(ChangeRequestStatusCommand command, CancellationToken ct)
    {
        var userId = currentUser.UserId;
        var actorId = userId ?? throw new InvalidOperationException(
            "An authenticated user ID is required.");

        var isCancel = command.Action == RequestAction.Cancel;

        var request = await ctx.Requests
            .Include(r => r.Listing).ThenInclude(l => l.Property)
            .Include(r => r.Requester)
            .FirstOrDefaultAsync(r => r.Id == command.RequestId && !r.IsDeleted, ct);

        var allowed = request is not null && (currentUser.IsAdmin || (isCancel
            ? request.RequesterId == userId
            : request.Listing.Property.OwnerId == userId));
        if (!allowed) throw Problems.NotFound("Zahtjev nije pronađen.");

        if (!isCancel && request!.RequesterId == userId)
            throw Problems.Invalid("status", "Ne možete odlučivati o vlastitom zahtjevu.");

        if (command.Action == RequestAction.Accept && !request!.Requester.IsEnabled)
            throw Problems.Invalid("status", "Račun podnosioca zahtjeva je onemogućen.");

        var note = isCancel ? null : command.Note;

        var listingStatus = command.Action == RequestAction.Accept
            ? await lifecycle.AcceptRequestAsync(request!, actorId, note, ct)
            : await lifecycle.CloseRequestAsync(request!, command.Action, actorId, note, ct);

        await ctx.SaveChangesCheckedAsync(ct);

        return new ChangeRequestStatusCommandDto
        {
            Status = request!.Status,
            ListingStatus = listingStatus,
            RespondedAtUtc = request.RespondedAtUtc
        };
    }
}