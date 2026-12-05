using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Listings.Common;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Sales.Commands.CompleteSale;

public sealed record CompleteSaleCommand : IRequest<CompleteSaleCommandDto>
{
    public int Id { get; init; }                 // set by the controller from the route
    public DateOnly TransactionDate { get; init; }
}

public sealed class CompleteSaleCommandDto
{
    public required ContractStatus Status { get; init; }
    public required ListingStatus ListingStatus { get; init; }
    public required DateOnly TransactionDate { get; init; }
}

public sealed class CompleteSaleCommandValidator : AbstractValidator<CompleteSaleCommand>
{
    public CompleteSaleCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.TransactionDate).NotEmpty().WithMessage("Unesite datum transakcije.");
    }
}