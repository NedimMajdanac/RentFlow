using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Sales.Common;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Sales.Commands.UpdateSale;

public sealed record UpdateSaleCommand : IRequest
{
    public int Id { get; init; }          // set by the controller from the route
    public decimal Price { get; init; }
    public int CurrencyId { get; init; }
}

public sealed class UpdateSaleCommandValidator : AbstractValidator<UpdateSaleCommand>
{
    public UpdateSaleCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.CurrencyId).GreaterThan(0);
    }
}