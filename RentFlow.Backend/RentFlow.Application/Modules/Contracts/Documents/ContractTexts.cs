using System.Globalization;
using RentFlow.Application.Modules.Contracts.Common;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Contracts.Documents;

public static class ContractTexts
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    /// <summary>1500 + "BAM" -> "1.500,00 KM" (independent of the server culture).</summary>
    public static string Money(decimal amount, string currencyCode)
    {
        var text = amount.ToString("N2", Inv).Replace(',', '\u0001').Replace('.', ',').Replace('\u0001', '.');
        var symbol = currencyCode == "BAM" ? "KM" : currencyCode;
        return $"{text} {symbol}";
    }

    /// <summary>"10.03.2027."</summary>
    public static string Date(DateOnly date) => date.ToString("dd.MM.yyyy", Inv) + ".";

    public static string Area(decimal value) => value.ToString("0.##", Inv).Replace('.', ',') + " m²";

    /// <summary>Bosnian plural: 1 dan, 2-4 dana, 5+ dana (11-14 always take the "many" form).</summary>
    public static string Plural(int count, string one, string few, string many)
    {
        var mod10 = count % 10;
        var mod100 = count % 100;
        if (mod10 == 1 && mod100 != 11) return one;
        if (mod10 is >= 2 and <= 4 && mod100 is < 12 or > 14) return few;
        return many;
    }

    /// <summary>"6 mjeseci (183 dana)"</summary>
    public static string Duration(DateOnly start, DateOnly end)
    {
        var days = end.DayNumber - start.DayNumber;
        var months = ContractTermsRules.Months(start, end);
        return $"{months} {Plural(months, "mjesec", "mjeseca", "mjeseci")} ({days} {Plural(days, "dan", "dana", "dana")})";
    }

    public static string PropertyKind(PropertyType type) => type switch
    {
        PropertyType.Apartment => "stan",
        PropertyType.House => "kuća",
        PropertyType.Commercial => "poslovni prostor",
        PropertyType.Land => "zemljište",
        PropertyType.Garage => "garaža",
        _ => "nekretnina"
    };

    public static string Floor(int floor, int? total) =>
        (floor < 0 ? "suteren" : floor == 0 ? "prizemlje" : $"{floor}. sprat") + (total is { } t ? $" (od {t})" : "");

    public static string Furnished(FurnishedStatus status) => status switch
    {
        FurnishedStatus.Furnished => "namješteno",
        FurnishedStatus.Partly => "djelimično namješteno",
        _ => "nenamješteno"
    };

    public static string Condition(PropertyCondition condition) => condition switch
    {
        PropertyCondition.NewBuild => "novogradnja",
        PropertyCondition.Renovated => "renovirano",
        PropertyCondition.Good => "dobro stanje",
        _ => "potrebna renovacija"
    };

    /// <summary>Rows of the "property" table; values that were never entered are left out.</summary>
    public static List<(string Label, string Value)> PropertyRows(ContractPropertyInfo p)
    {
        var rows = new List<(string, string)>
        {
            ("Vrsta nekretnine", Capitalize(PropertyKind(p.PropertyType))),
            ("Adresa", $"{p.Address}, {p.CityName}"),
            ("Površina", Area(p.AreaM2))
        };

        if (p.PlotAreaM2 is { } plot) rows.Add(("Površina zemljišta", Area(plot)));
        if (p.Rooms is { } rooms) rows.Add(("Broj soba", rooms.ToString(Inv)));
        if (p.Bathrooms is { } bathrooms) rows.Add(("Broj kupatila", bathrooms.ToString(Inv)));
        if (p.Floor is { } floor) rows.Add(("Sprat", Floor(floor, p.TotalFloors)));
        if (p.YearBuilt is { } year) rows.Add(("Godina izgradnje", year.ToString(Inv)));
        if (p.Condition is { } condition) rows.Add(("Stanje", Capitalize(Condition(condition))));
        if (p.FurnishedStatus is { } furnished) rows.Add(("Namještenost", Capitalize(Furnished(furnished))));

        return rows;
    }

    private static string Capitalize(string text) => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];

    /// <summary>1.95583 -> "1,95583", 1 -> "1,00" (at least two and at most twelve decimals).</summary>
    public static string Rate(decimal value) => value.ToString("0.00##########", Inv).Replace('.', ',');

}