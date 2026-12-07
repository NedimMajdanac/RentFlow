using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using RentFlow.Application.Modules.Contracts.Documents;
using RentFlow.Domain.Enums;

namespace RentFlow.Infrastructure.Pdf;

internal sealed class ContractPdfTemplate(ContractDocument d) : IDocument
{
    private static readonly string Muted = Colors.Grey.Darken1;
    private static readonly string Line = Colors.Grey.Lighten1;

    private bool IsRent => d.Type == ContractType.Rent;

    public DocumentMetadata GetMetadata() => new()
    {
        Title = $"{(IsRent ? "Ugovor o najmu nekretnine" : "Ugovor o kupoprodaji nekretnine")} {d.Number}",
        Author = "RentFlow",
        Creator = "RentFlow",
        CreationDate = new DateTimeOffset(DateTime.SpecifyKind(d.GeneratedAtUtc, DateTimeKind.Utc))
    };

    public void Compose(IDocumentContainer container)
    {
        container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(48);
            page.DefaultTextStyle(x => x.FontFamily(PdfFonts.Family).FontSize(10.5f).LineHeight(1.35f));

            // a big, light word behind the text for documents that are not in force
            if (Watermark() is { } mark)
                page.Background().AlignCenter().AlignMiddle().Rotate(-35)
                    .Text(mark).FontSize(84).Bold().FontColor(Colors.Grey.Lighten3);

            page.Header().PaddingBottom(10).BorderBottom(1).BorderColor(Line).Row(row =>
            {
                row.RelativeItem().Text("RentFlow").Bold().FontSize(16).FontColor(Colors.Blue.Darken2);
                row.ConstantItem(200).AlignRight().AlignMiddle().Text(d.Number).FontSize(9).FontColor(Muted);
            });

            page.Content().PaddingTop(14).Column(col =>
            {
                col.Item().AlignCenter().Text(IsRent ? "UGOVOR O NAJMU NEKRETNINE" : "UGOVOR O KUPOPRODAJI NEKRETNINE")
                    .Bold().FontSize(16);
                col.Item().PaddingTop(2).AlignCenter().Text($"Broj: {d.Number}").FontSize(9.5f).FontColor(Muted);

                if (StatusNote() is { } note)
                    col.Item().PaddingTop(10).Background(Colors.Amber.Lighten4).Padding(8)
                        .Text(note).FontSize(9.5f).FontColor(Colors.Amber.Darken4);

                col.Item().PaddingTop(12).Text($"Sastavljen u {d.Place}, dana {ContractTexts.Date(d.DraftedOn)}");

                col.Item().PaddingTop(10).Row(row =>
                {
                    row.RelativeItem().Element(c => Party(c, IsRent ? "ZAKUPODAVAC" : "PRODAVAC", d.FirstParty));
                    row.ConstantItem(12);
                    row.RelativeItem().Element(c => Party(c, IsRent ? "NAJMOPRIMAC" : "KUPAC", d.SecondParty));
                });

                if (IsRent) ComposeRental(col); else ComposeSale(col);

                col.Item().ShowEntire().PaddingTop(36).Row(row =>
                {
                    row.RelativeItem().Element(c => Signature(c, d.FirstParty.Name, IsRent ? "Zakupodavac" : "Prodavac"));
                    row.ConstantItem(40);
                    row.RelativeItem().Element(c => Signature(c, d.SecondParty.Name, IsRent ? "Najmoprimac" : "Kupac"));
                });

                col.Item().PaddingTop(18).Text(
                    "Dokument je generisan iz aplikacije RentFlow na osnovu podataka koje su unijele ugovorne strane.")
                    .FontSize(8.5f).FontColor(Muted);
            });

            page.Footer().BorderTop(0.5f).BorderColor(Line).PaddingTop(6).Row(row =>
            {
                row.RelativeItem().Text(t =>
                {
                    t.DefaultTextStyle(s => s.FontSize(8).FontColor(Muted));
                    t.Span($"{d.Number} · generisano {ContractTexts.Date(DateOnly.FromDateTime(d.GeneratedAtUtc))} " +
                           $"{d.GeneratedAtUtc:HH:mm} UTC");
                });
                row.ConstantItem(100).AlignRight().Text(t =>
                {
                    t.DefaultTextStyle(s => s.FontSize(8).FontColor(Muted));
                    t.Span("Stranica ");
                    t.CurrentPageNumber();
                    t.Span(" / ");
                    t.TotalPages();
                });
            });
        });
    }

    // ---------- rental contract ----------
    private void ComposeRental(ColumnDescriptor col)
    {
        var n = 1;
        string Title(string text) => $"Član {n++}. {text}";

        Article(col, Title("Predmet ugovora"), c =>
        {
            c.Item().Text("Zakupodavac daje, a najmoprimac uzima u najam nekretninu opisanu u nastavku:").Justify();
            c.Item().PaddingTop(4).Element(e => Table(e, ContractTexts.PropertyRows(d.Property)));
        });

        Article(col, Title("Trajanje najma"), c =>
        {
            var rows = new List<(string, string)> { ("Početak najma", ContractTexts.Date(d.StartDate)) };
            if (d.EndDate is { } end)
            {
                rows.Add(("Kraj najma", ContractTexts.Date(end)));
                rows.Add(("Trajanje", ContractTexts.Duration(d.StartDate, end)));
            }
            c.Item().Element(e => Table(e, rows));
            c.Item().PaddingTop(4).Text("Po isteku ugovorenog perioda ugovor prestaje važiti, osim ako se ugovorne strane " +
                                        "drugačije sporazumiju u pisanoj formi.").Justify();
        });

        Article(col, Title("Najamnina"), c =>
        {
            c.Item().Element(e => Table(e, new List<(string, string)>
            {
                ("Mjesečna najamnina", ContractTexts.Money(d.Amount, d.CurrencyCode)),
                ("Valuta", d.CurrencyCode)
            }));
            c.Item().PaddingTop(4).Text("Najamnina se plaća mjesečno u ugovorenom iznosu i valuti.").Justify();
        });

        if (d.Deposit is { } deposit && deposit > 0)
        {
            Article(col, Title("Depozit"), c =>
            {
                c.Item().Element(e => Table(e, new List<(string, string)> { ("Iznos depozita", ContractTexts.Money(deposit, d.CurrencyCode)) }));
                c.Item().PaddingTop(4).Text("Depozit se vraća najmoprimcu po prestanku najma, umanjen za eventualnu štetu " +
                                            "na nekretnini ili neizmirene obaveze.").Justify();
            });
        }

        Article(col, Title("Obaveze ugovornih strana"), c =>
        {
            c.Item().Text("Zakupodavac je dužan predati nekretninu u stanju pogodnom za ugovorenu upotrebu. " +
                          "Najmoprimac je dužan nekretninu koristiti pažnjom dobrog domaćina, redovno plaćati " +
                          "najamninu, snositi troškove tekućeg održavanja i ne davati nekretninu u podnajam " +
                          "bez saglasnosti zakupodavca.").Justify();
        });

        Article(col, Title("Raskid ugovora"), c =>
        {
            c.Item().Text("Svaka ugovorna strana može raskinuti ugovor u skladu s važećim propisima i ovim ugovorom. " +
                          "Raskid ugovora se evidentira u aplikaciji RentFlow.").Justify();
        });

        Article(col, Title("Završne odredbe"), c =>
        {
            c.Item().Text($"Na odnose koji nisu uređeni ovim ugovorom primjenjuju se važeći propisi Bosne i Hercegovine. " +
                          $"Za sporove je nadležan sud prema mjestu u kojem se nekretnina nalazi ({d.Place}). " +
                          "Ugovor stupa na snagu kada ga potpišu obje ugovorne strane.").Justify();
        });
    }

    // ---------- sale contract ----------
    private void ComposeSale(ColumnDescriptor col)
    {
        var n = 1;
        string Title(string text) => $"Član {n++}. {text}";

        Article(col, Title("Predmet ugovora"), c =>
        {
            c.Item().Text("Prodavac prodaje, a kupac kupuje nekretninu opisanu u nastavku:").Justify();
            c.Item().PaddingTop(4).Element(e => Table(e, ContractTexts.PropertyRows(d.Property)));
        });

        Article(col, Title("Kupoprodajna cijena"), c =>
        {
            c.Item().Element(e => Table(e, new List<(string, string)>
            {
                ("Dogovorena cijena", ContractTexts.Money(d.Amount, d.CurrencyCode)),
                ("Valuta", d.CurrencyCode),
                ("Datum dogovora", ContractTexts.Date(d.StartDate))
            }));
        });

        Article(col, Title("Realizacija prodaje"), c =>
        {
            c.Item().Text(d.CompletedOn is { } done
                ? $"Prodaja je realizovana dana {ContractTexts.Date(done)}."
                : "Datum predaje nekretnine utvrđuju ugovorne strane sporazumno, a bit će evidentiran " +
                  "u aplikaciji RentFlow nakon realizacije prodaje.").Justify();
        });

        Article(col, Title("Izjave i obaveze"), c =>
        {
            c.Item().Text("Prodavac izjavljuje da je nekretnina u njegovom vlasništvu i da nije opterećena pravima trećih " +
                          "lica. Kupac se obavezuje isplatiti dogovorenu cijenu u ugovorenoj valuti, a prodavac " +
                          "predati nekretninu kupcu.").Justify();
        });

        Article(col, Title("Notarska obrada i upis"), c =>
        {
            c.Item().Text("Ugovorne strane su upoznate da je za prenos prava vlasništva na nekretnini potrebna " +
                          "notarska obrada ugovora i upis u zemljišne knjige, u skladu s važećim propisima.").Justify();
        });

        Article(col, Title("Završne odredbe"), c =>
        {
            c.Item().Text("Na odnose koji nisu uređeni ovim ugovorom primjenjuju se važeći propisi Bosne i Hercegovine. " +
                          $"Za sporove je nadležan sud prema mjestu u kojem se nekretnina nalazi ({d.Place}). " +
                          "Ugovor stupa na snagu kada ga potpišu obje ugovorne strane.").Justify();
        });
    }

    // ---------- shared building blocks ----------
    private string? Watermark() => d.Status switch
    {
        ContractStatus.Draft => "NACRT",
        ContractStatus.Terminated => "RASKINUT",
        _ => null
    };

    private string? StatusNote() => d.Status switch
    {
        ContractStatus.Draft => "NACRT: ugovor nije na snazi dok ga ne potpišu obje ugovorne strane.",
        ContractStatus.Terminated => "Ovaj ugovor je raskinut i više ne proizvodi pravno dejstvo.",
        _ => null
    };

    private static void Article(ColumnDescriptor col, string title, Action<ColumnDescriptor> body) =>
        col.Item().ShowEntire().PaddingTop(14).Column(c =>
        {
            c.Item().Text(title).Bold().FontSize(11.5f);
            c.Item().PaddingTop(4).Column(body);
        });

    private static void Table(IContainer container, IEnumerable<(string Label, string Value)> rows) =>
        container.Table(table =>
        {
            table.ColumnsDefinition(c =>
            {
                c.ConstantColumn(150);
                c.RelativeColumn();
            });

            foreach (var (label, value) in rows)
            {
                table.Cell().Element(Cell).Text(label).FontColor(Muted);
                table.Cell().Element(Cell).Text(value).Bold();
            }
        });

    private static IContainer Cell(IContainer c) => c.BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).PaddingVertical(4);

    private static void Party(IContainer container, string role, ContractPartyInfo p) =>
        container.Border(0.5f).BorderColor(Line).Padding(8).Column(col =>
        {
            col.Item().Text(role).Bold().FontSize(8.5f).FontColor(Muted);
            col.Item().PaddingTop(2).Text(p.Name).Bold().FontSize(11.5f);
            PartyLine(col, "Adresa", p.AddressLine);
            PartyLine(col, "Telefon", p.Phone);
            PartyLine(col, "Email", p.Email);
        });

    private static void PartyLine(ColumnDescriptor col, string label, string? value) =>
        col.Item().Text(t =>
        {
            t.Span($"{label}: ").FontColor(Muted);
            t.Span(string.IsNullOrWhiteSpace(value) ? "—" : value);
        });

    private static void Signature(IContainer container, string name, string role) =>
        container.BorderTop(0.7f).PaddingTop(4).Column(col =>
        {
            col.Item().AlignCenter().Text(name).FontSize(9.5f);
            col.Item().AlignCenter().Text(role).FontSize(8.5f).FontColor(Muted);
        });
}