using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Admin.Common;
using RentFlow.Application.Modules.Requests.Commands.ChangeRequestStatus;
using RentFlow.Application.Modules.Requests.Common;

namespace RentFlow.Application.Modules.Admin.Requests.Commands.AdminChangeRequestStatus;

public sealed record AdminChangeRequestStatusCommand(int RequestId, RequestAction Action, string? Note = null)
    : IRequest<ChangeRequestStatusCommandDto>;

public sealed class AdminChangeRequestStatusCommandValidator : AbstractValidator<AdminChangeRequestStatusCommand>
{
    public AdminChangeRequestStatusCommandValidator()
    {
        RuleFor(x => x.RequestId).GreaterThan(0);
        RuleFor(x => x.Action).IsInEnum()
            .Must(AdminRequestRules.IsPermitted).WithMessage("Ova akcija nije dozvoljena administratoru.");
        RuleFor(x => x.Note).MaximumLength(1000);
    }
}