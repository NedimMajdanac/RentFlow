using FluentValidation;
using MediatR;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Sales.Commands.CreateSale;

public sealed record CreateSaleCommand : IRequest<CreateSaleCommandDto>
{
    public int RequestId { get; init; }
    public decimal? Price { get; init; }
    public int? CurrencyId { get; init; }
}

public sealed class CreateSaleCommandDto
{
    public required int Id { get; init; }
    public required ContractStatus Status { get; init; }
}

public sealed class CreateSaleCommandValidator : AbstractValidator<CreateSaleCommand>
{
    public CreateSaleCommandValidator()
    {
        RuleFor(x => x.RequestId).GreaterThan(0);
        RuleFor(x => x.CurrencyId).GreaterThan(0).When(x => x.CurrencyId.HasValue);
    }
}