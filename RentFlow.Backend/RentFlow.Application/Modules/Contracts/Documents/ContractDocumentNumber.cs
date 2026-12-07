using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Contracts.Documents;

public static class ContractDocumentNumber
{
    /// <summary>RF-N-000123 for a rental (najam), RF-P-000123 for a sale (prodaja).</summary>
    public static string For(ContractType type, int id) => $"RF-{(type == ContractType.Rent ? 'N' : 'P')}-{id:D6}";
}