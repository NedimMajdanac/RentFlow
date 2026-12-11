using Microsoft.Extensions.Options;
using RentFlow.Application.Modules.Currencies.Common;
using RentFlow.Shared.Options;

namespace RentFlow.Infrastructure.Common;

public sealed class CurrencyOptionsValidator : IValidateOptions<CurrencyOptions>
{
    public ValidateOptionsResult Validate(string? name, CurrencyOptions options)
    {
        var error = CurrencyRules.ValidateOptions(options.BaseCurrency, options.Supported);
        return error is null ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(error);
    }
}