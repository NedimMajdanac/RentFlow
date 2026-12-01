using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Contracts.Common;
using RentFlow.Application.Modules.Properties.Common;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Contracts.Commands.UpdateContract;

public sealed record UpdateContractCommand : IRequest
{
    public int Id { get; init; }                 
    public DateOnly StartDate { get; init; }
    public DateOnly EndDate { get; init; }
    public decimal Amount { get; init; }
    public int CurrencyId { get; init; }
    public decimal? Deposit { get; init; }
}

public sealed class UpdateContractCommandValidator : AbstractValidator<UpdateContractCommand>
{
    public UpdateContractCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.CurrencyId).GreaterThan(0);
    }
}

