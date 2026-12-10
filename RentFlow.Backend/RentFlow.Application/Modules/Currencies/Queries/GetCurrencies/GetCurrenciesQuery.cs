using System;
using System.Collections.Generic;
using System.Text;

namespace RentFlow.Application.Modules.Currencies.Queries.GetCurrencies
{
    public sealed class GetCurrenciesQuery : IRequest<List<GetCurrenciesQueryDto>>;

    public sealed class GetCurrenciesQueryDto
    {
        public required int Id { get; init; }
        public required string Code { get; init; }   // BAM, EUR
        public required string? Name { get; init; }
        public required bool IsBase { get; init; }
    }

    public sealed class GetCurrenciesQueryHandler(ICurrencyConverter converter)
        : IRequestHandler<GetCurrenciesQuery, List<GetCurrenciesQueryDto>>
    {
        public async Task<List<GetCurrenciesQueryDto>> Handle(GetCurrenciesQuery request, CancellationToken ct)
            => (await converter.GetSupportedAsync(ct))
                .Select(c => new GetCurrenciesQueryDto { Id = c.Id, Code = c.Code, Name = c.Name, IsBase = c.IsBase })
                .ToList();
    }
}
