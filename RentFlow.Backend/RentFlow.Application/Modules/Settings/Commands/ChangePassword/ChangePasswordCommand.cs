using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Modules.Settings.Common;

namespace RentFlow.Application.Modules.Settings.Commands.ChangePassword;

public sealed record ChangePasswordCommand : IRequest
{
    public string CurrentPassword { get; init; } = "";
    public string NewPassword { get; init; } = "";
    public string ConfirmPassword { get; init; } = "";
}

public sealed class ChangePasswordCommandValidator : AbstractValidator<ChangePasswordCommand>
{
    public ChangePasswordCommandValidator()
    {
        RuleFor(x => x).Custom((x, context) =>
        {
            foreach (var (field, message) in SettingsRules.Validate(x.CurrentPassword, x.NewPassword, x.ConfirmPassword))
                context.AddFailure(field, message);
        });
    }
}