using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Contracts.Common;

public static class ContractTypes
{
    /// <summary>A rental listing produces rental contracts, a sale listing produces sale contracts.</summary>
    public static ContractType For(ListingType type) => type == ListingType.Rent ? ContractType.Rent : ContractType.Sale;
}