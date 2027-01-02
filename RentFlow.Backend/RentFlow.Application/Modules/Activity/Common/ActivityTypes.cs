using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Activity.Common;

public sealed record ActivityTypeInfo(ActivityType Type, string Label, string Group);

public static class ActivityTypes
{
    public const string Account = "Račun";
    public const string Properties = "Nekretnine";
    public const string Listings = "Oglasi";
    public const string Requests = "Zahtjevi";
    public const string Contracts = "Ugovori";
    public const string Payments = "Uplate";
    public const string Refunds = "Povrati";

    public static readonly IReadOnlyList<ActivityTypeInfo> All =
    [
        new(ActivityType.UserRegistered, "Registracija", Account),
        new(ActivityType.UserLoggedIn, "Prijava", Account),
        new(ActivityType.PasswordChanged, "Promjena lozinke", Account),
        new(ActivityType.SignedOutEverywhere, "Odjava sa svih uređaja", Account),

        new(ActivityType.PropertyCreated, "Nekretnina dodana", Properties),
        new(ActivityType.PropertyUpdated, "Nekretnina izmijenjena", Properties),
        new(ActivityType.PropertyDeleted, "Nekretnina obrisana", Properties),

        new(ActivityType.ListingCreated, "Oglas kreiran", Listings),
        new(ActivityType.ListingUpdated, "Oglas izmijenjen", Listings),
        new(ActivityType.ListingDeleted, "Oglas obrisan", Listings),
        new(ActivityType.ListingPublished, "Oglas objavljen", Listings),
        new(ActivityType.ListingUnpublished, "Oglas povučen", Listings),
        new(ActivityType.ListingClosed, "Oglas zatvoren", Listings),
        new(ActivityType.ListingReopened, "Oglas ponovo otvoren", Listings),

        new(ActivityType.RequestCreated, "Zahtjev poslan", Requests),
        new(ActivityType.RequestAccepted, "Zahtjev prihvaćen", Requests),
        new(ActivityType.RequestRejected, "Zahtjev odbijen", Requests),
        new(ActivityType.RequestCancelled, "Zahtjev otkazan", Requests),

        new(ActivityType.ContractCreated, "Ugovor kreiran", Contracts),
        new(ActivityType.ContractActivated, "Ugovor aktiviran", Contracts),
        new(ActivityType.ContractCompleted, "Ugovor završen", Contracts),
        new(ActivityType.ContractTerminated, "Ugovor raskinut", Contracts),
        new(ActivityType.SaleCompleted, "Prodaja evidentirana", Contracts),

        new(ActivityType.PaymentRecorded, "Uplata evidentirana", Payments),
        new(ActivityType.PaymentConfirmed, "Uplata potvrđena", Payments),
        new(ActivityType.PaymentRejected, "Uplata odbijena", Payments),
        new(ActivityType.PaymentCurrencyChanged, "Valuta uplate promijenjena", Payments),

        new(ActivityType.RefundRecorded, "Povrat evidentiran", Refunds),
        new(ActivityType.RefundConfirmed, "Povrat potvrđen", Refunds),
        new(ActivityType.RefundRejected, "Povrat odbijen", Refunds),
    ];

    private static readonly Dictionary<ActivityType, ActivityTypeInfo> ByType = All.ToDictionary(i => i.Type);

    public static string LabelOf(ActivityType type) => ByType.TryGetValue(type, out var i) ? i.Label : type.ToString();
    public static string GroupOf(ActivityType type) => ByType.TryGetValue(type, out var i) ? i.Group : "";
}