using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Admin.Common;
using RentFlow.Application.Modules.Listings.Commands.ChangeListingStatus;   // TODO(starter): namespace of the existing command
using RentFlow.Application.Modules.Listings.Common;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Admin.Listings.Commands.AdminChangeListingStatus;

public sealed record AdminChangeListingStatusCommand(int ListingId, ListingAction Action) : IRequest<AdminListingActionDto>;

public sealed class AdminListingActionDto
{
    public required ListingStatus Status { get; init; }
}

public sealed class AdminChangeListingStatusCommandValidator : AbstractValidator<AdminChangeListingStatusCommand>
{
    public AdminChangeListingStatusCommandValidator()
    {
        RuleFor(x => x.ListingId).GreaterThan(0);
        RuleFor(x => x.Action).IsInEnum()
            .Must(AdminListingRules.IsPermitted).WithMessage("Ova akcija nije dozvoljena administratoru.");
    }
}