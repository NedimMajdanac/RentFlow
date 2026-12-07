using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Modules.Contracts.Documents;

namespace RentFlow.Infrastructure.Pdf;

public sealed class QuestPdfContractGenerator : IContractPdfGenerator
{
    static QuestPdfContractGenerator()
    {
        QuestPDF.Settings.License = LicenseType.Community;
        PdfFonts.Register();
    }

    public byte[] Generate(ContractDocument document) => new ContractPdfTemplate(document).GeneratePdf();
}