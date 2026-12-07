using System.Text.RegularExpressions;
using RentFlow.Application.Modules.Contracts.Documents;
using RentFlow.Domain.Enums;
using RentFlow.Infrastructure.Pdf;
using UglyToad.PdfPig;
using Xunit;

public class ContractTextsTests
{
    [Theory]
    [InlineData(1500, "BAM", "1.500,00 KM")]
    [InlineData(185000.5, "EUR", "185.000,50 EUR")]
    [InlineData(0.5, "BAM", "0,50 KM")]
    public void Money_uses_bosnian_separators(double amount, string code, string expected)
        => Assert.Equal(expected, ContractTexts.Money((decimal)amount, code));

    [Fact]
    public void Dates_are_formatted_day_month_year()
        => Assert.Equal("05.03.2027.", ContractTexts.Date(new DateOnly(2027, 3, 5)));

    [Theory]
    [InlineData(1, "dan")]
    [InlineData(2, "dana")]
    [InlineData(5, "dana")]
    [InlineData(11, "dana")]
    [InlineData(21, "dan")]
    public void Plural_follows_bosnian_rules(int count, string expected)
        => Assert.Equal(expected, ContractTexts.Plural(count, "dan", "dana", "dana"));

    [Theory]
    [InlineData(-1, null, "suteren")]
    [InlineData(0, null, "prizemlje")]
    [InlineData(3, 6, "3. sprat (od 6)")]
    public void Floor_labels(int floor, int? total, string expected)
        => Assert.Equal(expected, ContractTexts.Floor(floor, total));

    [Fact]
    public void Document_numbers_distinguish_rentals_from_sales()
    {
        Assert.Equal("RF-N-000123", ContractDocumentNumber.For(ContractType.Rent, 123));
        Assert.Equal("RF-P-000007", ContractDocumentNumber.For(ContractType.Sale, 7));
    }

    [Fact]
    public void Property_rows_leave_out_values_that_were_never_entered()
    {
        var rows = ContractTexts.PropertyRows(new ContractPropertyInfo
        {
            PropertyType = PropertyType.Land,
            Address = "Blagaj bb",
            CityName = "Mostar",
            AreaM2 = 800
        });

        Assert.Equal(new[] { "Vrsta nekretnine", "Adresa", "Površina" }, rows.Select(r => r.Label));
    }
}

public class ContractPdfTests
{
    private static readonly QuestPdfContractGenerator Generator = new();

    private static ContractDocument Rental(ContractStatus status = ContractStatus.Active, decimal? deposit = 1500m) => new()
    {
        Type = ContractType.Rent,
        Number = "RF-N-000123",
        Status = status,
        GeneratedAtUtc = new DateTime(2027, 3, 10, 9, 30, 0, DateTimeKind.Utc),
        DraftedOn = new DateOnly(2027, 3, 1),
        Place = "Sarajevo",
        FirstParty = new ContractPartyInfo { Name = "Amir Hadžić", Email = "vlasnik1@rentflow.ba", Phone = "+387 61 123 456", Address = "Zmaja od Bosne 12", City = "Sarajevo" },
        SecondParty = new ContractPartyInfo { Name = "Emir Begić", Email = "korisnik1@rentflow.ba" },   // no phone, no address
        Property = new ContractPropertyInfo { PropertyType = PropertyType.Apartment, Address = "Zmaja od Bosne 12", CityName = "Sarajevo", AreaM2 = 58, Rooms = 2, Floor = 3, TotalFloors = 6 },
        StartDate = new DateOnly(2027, 4, 1),
        EndDate = new DateOnly(2027, 10, 1),
        Amount = 1500m,
        CurrencyCode = "BAM",
        Deposit = deposit,
        CompletedOn = null
    };

    private static ContractDocument Sale(DateOnly? completedOn = null) => new()
    {
        Type = ContractType.Sale,
        Number = "RF-P-000045",
        Status = completedOn is null ? ContractStatus.Active : ContractStatus.Completed,
        GeneratedAtUtc = new DateTime(2027, 3, 10, 9, 30, 0, DateTimeKind.Utc),
        DraftedOn = new DateOnly(2027, 2, 20),
        Place = "Mostar",
        FirstParty = new ContractPartyInfo { Name = "Lejla Kovačević", Email = "vlasnik2@rentflow.ba" },
        SecondParty = new ContractPartyInfo { Name = "Ivana Marić", Email = "korisnik2@rentflow.ba" },
        Property = new ContractPropertyInfo { PropertyType = PropertyType.Land, Address = "Blagaj bb", CityName = "Mostar", AreaM2 = 800, PlotAreaM2 = 800 },
        StartDate = new DateOnly(2027, 2, 20),
        EndDate = null,
        Amount = 45000m,
        CurrencyCode = "BAM",
        Deposit = null,
        CompletedOn = completedOn
    };

    /// <summary>All text of the PDF on one line, so assertions do not depend on line breaks.</summary>
    private static string TextOf(byte[] pdf)
    {
        using var document = PdfDocument.Open(pdf);
        var text = string.Join(" ", document.GetPages().Select(p => p.Text));
        return Regex.Replace(text, @"\s+", " ");
    }

    [Fact]
    public void Output_is_a_pdf_file()
    {
        var bytes = Generator.Generate(Rental());
        Assert.True(bytes.Length > 1000);
        Assert.Equal("%PDF-", System.Text.Encoding.ASCII.GetString(bytes, 0, 5));
    }

    [Fact]
    public void Rental_contains_the_stored_data()
    {
        var text = TextOf(Generator.Generate(Rental()));

        Assert.Contains("UGOVOR O NAJMU NEKRETNINE", text);
        Assert.Contains("RF-N-000123", text);
        Assert.Contains("vlasnik1@rentflow.ba", text);
        Assert.Contains("korisnik1@rentflow.ba", text);
        Assert.Contains("Zmaja od Bosne 12", text);
        Assert.Contains("01.04.2027.", text);        // start
        Assert.Contains("01.10.2027.", text);        // end
        Assert.Contains("1.500,00 KM", text);        // rent and deposit
        Assert.Contains("Depozit", text);
    }

    [Fact]
    public void Rental_without_a_deposit_has_no_deposit_article()
        => Assert.DoesNotContain("Iznos depozita", TextOf(Generator.Generate(Rental(deposit: null))));

    [Fact]
    public void Sale_contains_the_price_and_the_transaction_date()
    {
        var text = TextOf(Generator.Generate(Sale(completedOn: new DateOnly(2027, 3, 5))));

        Assert.Contains("UGOVOR O KUPOPRODAJI NEKRETNINE", text);
        Assert.Contains("RF-P-000045", text);
        Assert.Contains("45.000,00 KM", text);
        Assert.Contains("Prodaja je realizovana dana 05.03.2027.", text);
        Assert.Contains("Blagaj bb", text);
    }

    [Fact]
    public void Sale_that_is_not_completed_has_no_transaction_date()
        => Assert.DoesNotContain("Prodaja je realizovana", TextOf(Generator.Generate(Sale())));

    [Theory]
    [InlineData(ContractStatus.Draft, "NACRT")]
    [InlineData(ContractStatus.Terminated, "RASKINUT")]
    public void Documents_that_are_not_in_force_are_marked(ContractStatus status, string mark)
        => Assert.Contains(mark, TextOf(Generator.Generate(Rental(status))));

    [Fact]
    public void Active_document_has_no_draft_mark()
        => Assert.DoesNotContain("NACRT", TextOf(Generator.Generate(Rental(ContractStatus.Active))));

    [Fact]
    public void Very_long_values_do_not_break_the_layout()
    {
        var doc = Rental();
        var longAddress = string.Join(" ", Enumerable.Repeat("Ulica Ive Andrića", 15));
        var bytes = Generator.Generate(new ContractDocument
        {
            Type = doc.Type,
            Number = doc.Number,
            Status = doc.Status,
            GeneratedAtUtc = doc.GeneratedAtUtc,
            DraftedOn = doc.DraftedOn,
            Place = doc.Place,
            FirstParty = doc.FirstParty,
            SecondParty = doc.SecondParty,
            Property = new ContractPropertyInfo { PropertyType = PropertyType.House, Address = longAddress, CityName = "Travnik", AreaM2 = 160 },
            StartDate = doc.StartDate,
            EndDate = doc.EndDate,
            Amount = doc.Amount,
            CurrencyCode = doc.CurrencyCode,
            Deposit = doc.Deposit,
            CompletedOn = null
        });

        Assert.Equal("%PDF-", System.Text.Encoding.ASCII.GetString(bytes, 0, 5));
    }
}