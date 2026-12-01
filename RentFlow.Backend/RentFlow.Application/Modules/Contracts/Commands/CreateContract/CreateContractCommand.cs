using FluentValidation;
using MediatR;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Contracts.Commands.CreateContract;

public sealed record CreateContractCommand : IRequest<CreateContractCommandDto>
{
    public int RequestId { get; init; }

    // All terms are optional: anything left out is taken from the accepted request and the listing.
    public DateOnly? StartDate { get; init; }
    public DateOnly? EndDate { get; init; }
    public decimal? Amount { get; init; }
    public int? CurrencyId { get; init; }
    public decimal? Deposit { get; init; }
}

public sealed class CreateContractCommandDto
{
    public required int Id { get; init; }
    public required ContractStatus Status { get; init; }
}

public sealed class CreateContractCommandValidator : AbstractValidator<CreateContractCommand>
{
    public CreateContractCommandValidator()
    {
        RuleFor(x => x.RequestId).GreaterThan(0);
        RuleFor(x => x.CurrencyId).GreaterThan(0).When(x => x.CurrencyId.HasValue);
    }
}