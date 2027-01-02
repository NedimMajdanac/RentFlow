using MediatR;
using RentFlow.Application.Modules.Auth.Commands.Login;
using RentFlow.Application.Modules.Auth.Commands.Register;
using RentFlow.Application.Modules.Contracts.Commands.ChangeContractStatus;
using RentFlow.Application.Modules.Contracts.Commands.CreateContract;
using RentFlow.Application.Modules.Contracts.Common;
using RentFlow.Application.Modules.Contracts.Documents;
using RentFlow.Application.Modules.Listings.Commands.ChangeListingStatus;
using RentFlow.Application.Modules.Listings.Commands.CreateListing;
using RentFlow.Application.Modules.Listings.Commands.DeleteListing;
using RentFlow.Application.Modules.Listings.Commands.UpdateListing;
using RentFlow.Application.Modules.Properties.Commands.CreateProperty;
using RentFlow.Application.Modules.Properties.Commands.DeleteProperty;
using RentFlow.Application.Modules.Properties.Commands.UpdateProperty;
using RentFlow.Application.Modules.Refunds.Commands.RecordRefund;
using RentFlow.Application.Modules.Refunds.Commands.ResolveRefund;
using RentFlow.Application.Modules.Requests.Commands.ChangeRequestStatus;
using RentFlow.Application.Modules.Requests.Commands.CreateRequest;
using RentFlow.Application.Modules.Requests.Common;
using RentFlow.Application.Modules.Sales.Commands.CompleteSale;
using RentFlow.Application.Modules.Sales.Commands.CreateSale;
using RentFlow.Application.Modules.Settings.Commands.ChangePassword;
using RentFlow.Application.Modules.Settings.Commands.SignOutEverywhere;
using RentFlow.Application.Modules.Transactions.Commands.ChangeTransactionCurrency;
using RentFlow.Application.Modules.Transactions.Commands.RecordTransaction;
using RentFlow.Application.Modules.Transactions.Commands.ResolveTransaction;
using RentFlow.Application.Modules.Transactions.Common;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Activity.Common;

/// <summary>
/// The list of the actions that are recorded: for each command, how to describe it and which record it is about.
/// Only commands in this list are ever recorded; queries and everything else pass through untouched.
/// </summary>
public static partial class ActivityCatalog
{
    private static readonly Dictionary<Type, Func<object, object?, ActivityInfo?>> Map = [];

    static ActivityCatalog()
    {
        RegisterKnown();
    }

    public static Func<object, object?, ActivityInfo?>? Find(Type requestType) => Map.GetValueOrDefault(requestType);

    public static IReadOnlyCollection<Type> RegisteredRequests => Map.Keys;

    /// <summary>The activity of a command that has succeeded, or null when nothing is to be recorded.</summary>
    public static ActivityInfo? Resolve(object request, object? response) => Find(request.GetType())?.Invoke(request, response);

    /// <summary>Adds one command. A command can be registered only once: a duplicate fails when the application starts.</summary>
    private static void On<TRequest, TResponse>(Func<TRequest, TResponse, ActivityInfo?> resolve) where TRequest : notnull
        => Map.Add(typeof(TRequest), (req, res) => resolve((TRequest)req, (TResponse)res!));

    private static void RegisterKnown()
    {
        // account
        On<ChangePasswordCommand, Unit>((_, _) => new ActivityInfo(ActivityType.PasswordChanged, "Promjena lozinke", ActivityEntityType.User));
        On<SignOutEverywhereCommand, Unit>((_, _) => new ActivityInfo(ActivityType.SignedOutEverywhere, "Odjava sa svih uređaja", ActivityEntityType.User));
        On<RegisterCommand, RegisterCommandDto>((c, _) =>
            new ActivityInfo(ActivityType.UserRegistered, "Registracija korisnika", ActivityEntityType.User, ActorEmail: c.Email));

        On<LoginCommand, LoginCommandDto>((c, _) =>
            new ActivityInfo(ActivityType.UserLoggedIn, "Prijava u aplikaciju", ActivityEntityType.User, ActorEmail: c.Email));

        // properties 
        On<CreatePropertyCommand, CreatePropertyCommandDto>((_, r) =>
            new ActivityInfo(ActivityType.PropertyCreated, $"Dodana nekretnina #{r.Id}", ActivityEntityType.Property, r.Id));

        On<UpdatePropertyCommand, Unit>((c, _) =>
            new ActivityInfo(ActivityType.PropertyUpdated, $"Izmijenjena nekretnina #{c.Id}", ActivityEntityType.Property, c.Id));

        On<DeletePropertyCommand, Unit>((c, _) =>
            new ActivityInfo(ActivityType.PropertyDeleted, $"Obrisana nekretnina #{c.Id}", ActivityEntityType.Property, c.Id));


        // requests 
        On<ChangeRequestStatusCommand, ChangeRequestStatusCommandDto>((c, _) => c.Action switch
        {
            RequestAction.Accept => new ActivityInfo(ActivityType.RequestAccepted, $"Prihvaćen zahtjev #{c.RequestId}", ActivityEntityType.Request, c.RequestId),
            RequestAction.Reject => new ActivityInfo(ActivityType.RequestRejected, $"Odbijen zahtjev #{c.RequestId}", ActivityEntityType.Request, c.RequestId),
            RequestAction.Cancel => new ActivityInfo(ActivityType.RequestCancelled, $"Otkazan zahtjev #{c.RequestId}", ActivityEntityType.Request, c.RequestId),
            _ => null
        });

        On<CreateRequestCommand, CreateRequestCommandDto>((c, r) =>
            new ActivityInfo(
                ActivityType.RequestCreated,
                $"Poslan zahtjev za {(r.ListingType == ListingType.Rent ? "najam" : "kupovinu")} oglasa #{c.ListingId}",
                ActivityEntityType.Request, r.Id));

        // contracts and sales 
        On<CreateContractCommand, CreateContractCommandDto>((c, r) => new ActivityInfo(
            ActivityType.ContractCreated,
            $"Kreiran ugovor o najmu {ContractDocumentNumber.For(ContractType.Rent, r.Id)} iz zahtjeva #{c.RequestId}",
            ActivityEntityType.Contract, r.Id));

        On<CreateSaleCommand, CreateSaleCommandDto>((c, r) => new ActivityInfo(
            ActivityType.ContractCreated,
            $"Kreiran dogovor o kupoprodaji {ContractDocumentNumber.For(ContractType.Sale, r.Id)} iz zahtjeva #{c.RequestId}",
            ActivityEntityType.Contract, r.Id));

        On<CompleteSaleCommand, CompleteSaleCommandDto>((c, r) => new ActivityInfo(
            ActivityType.SaleCompleted,
            $"Evidentirana prodaja {ContractDocumentNumber.For(ContractType.Sale, c.Id)}, datum transakcije {ContractTexts.Date(r.TransactionDate)}",
            ActivityEntityType.Contract, c.Id));
        // contracts: activate, complete and terminate are one command with an action 
        On<ChangeContractStatusCommand, ChangeContractStatusCommandDto>((c, _) => c.Action switch
        {
            ContractAction.Activate => new ActivityInfo(ActivityType.ContractActivated, $"Aktiviran ugovor #{c.ContractId}", ActivityEntityType.Contract, c.ContractId),
            ContractAction.Complete => new ActivityInfo(ActivityType.ContractCompleted, $"Završen ugovor #{c.ContractId}", ActivityEntityType.Contract, c.ContractId),
            ContractAction.Terminate => new ActivityInfo(ActivityType.ContractTerminated, $"Raskinut ugovor #{c.ContractId}", ActivityEntityType.Contract, c.ContractId),
            _ => null
        });

        // payments
        On<RecordTransactionCommand, RecordTransactionCommandDto>((c, r) =>
            r.AlreadyRecorded
                ? null   // a repeat of a request that was already handled is the same payment, not a new one
                : new ActivityInfo(
                    ActivityType.PaymentRecorded,
                    $"{(r.Status == TransactionStatus.Pending ? "Prijavljena" : "Evidentirana")} uplata ({ActivityTexts.Purpose(c.Purpose)}) " +
                    $"{ContractTexts.Money(r.PaidAmount, r.PaidCurrencyCode)} za ugovor #{c.ContractId}",
                    ActivityEntityType.Transaction, r.Id));

        On<ResolveTransactionCommand, ResolveTransactionCommandDto>((c, _) => c.Action switch
        {
            TransactionAction.Confirm => new ActivityInfo(ActivityType.PaymentConfirmed, $"Potvrđena uplata #{c.TransactionId}", ActivityEntityType.Transaction, c.TransactionId),
            TransactionAction.Fail => new ActivityInfo(ActivityType.PaymentRejected, $"Odbijena uplata #{c.TransactionId}", ActivityEntityType.Transaction, c.TransactionId),
            _ => null
        });

        On<ChangeTransactionCurrencyCommand, ChangeTransactionCurrencyCommandDto>((_, r) => new ActivityInfo(
            ActivityType.PaymentCurrencyChanged,
            $"Promijenjena valuta uplate #{r.TransactionId}: {ContractTexts.Money(r.PreviousPaidAmount, r.PreviousCurrencyCode)} → {ContractTexts.Money(r.PaidAmount, r.CurrencyCode)}",
            ActivityEntityType.Transaction, r.TransactionId));

        // refunds
        On<RecordRefundCommand, RecordRefundCommandDto>((c, r) =>
            r.AlreadyRecorded
                ? null
                : new ActivityInfo(
                    ActivityType.RefundRecorded,
                    $"{(r.Status == RefundStatus.Pending ? "Najavljen" : "Evidentiran")} povrat {ContractTexts.Money(r.Amount, r.CurrencyCode)} za uplatu #{c.TransactionId}",
                    ActivityEntityType.Refund, r.Id));

        On<ResolveRefundCommand, ResolveRefundCommandDto>((c, _) => c.Action switch
        {
            TransactionAction.Confirm => new ActivityInfo(ActivityType.RefundConfirmed, $"Potvrđen povrat #{c.RefundId}", ActivityEntityType.Refund, c.RefundId),
            TransactionAction.Fail => new ActivityInfo(ActivityType.RefundRejected, $"Odbijen povrat #{c.RefundId}", ActivityEntityType.Refund, c.RefundId),
            _ => null
        });
        // publish, withdraw, close and reopen are one command with an action (admins use it too, through their own commands)
        On<ChangeListingStatusCommand, ChangeListingStatusCommandDto>((c, _) =>
            ActivityTexts.ForListingAction(c.Action) is { } a
                ? new ActivityInfo(a.Type, $"Oglas #{c.Id} {a.Verb}", ActivityEntityType.Listing, c.Id)
                : null);
        On<CreateListingCommand, CreateListingCommandDto>((_, r) =>
            new ActivityInfo(ActivityType.ListingCreated, $"Kreiran oglas #{r.Id}", ActivityEntityType.Listing, r.Id));

        On<UpdateListingCommand, Unit>((c, _) =>
            new ActivityInfo(ActivityType.ListingUpdated, $"Izmijenjen oglas #{c.Id}", ActivityEntityType.Listing, c.Id));

        On<DeleteListingCommand, Unit>((c, _) =>
            new ActivityInfo(ActivityType.ListingDeleted, $"Obrisan oglas #{c.Id}", ActivityEntityType.Listing, c.Id));
    }
}