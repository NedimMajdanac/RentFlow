using RentFlow.Application.Modules.Contracts.Documents;

namespace RentFlow.Application.Abstractions;

public interface IContractPdfGenerator
{
    /// <summary>Renders the contract document (rental or sale, by its type) as a PDF file.</summary>
    byte[] Generate(ContractDocument document);
}