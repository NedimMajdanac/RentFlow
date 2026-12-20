using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Contracts.Common;
using RentFlow.Application.Modules.Contracts.Documents;
using RentFlow.Application.Modules.Properties.Common;
using RentFlow.Application.Modules.Requests.Common;
using RentFlow.Application.Modules.Sales.Common;
using RentFlow.Application.Modules.Transactions.Common;
using RentFlow.Domain.Entities;
using RentFlow.Domain.Entities.Deals;
using RentFlow.Domain.Entities.Finance;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Listings.Common;

/// <summary>
/// Keeps requests, contracts and listings consistent. Callers load the entities (tracked, with their
/// navigation properties), call one method, and save once, so everything changes in one transaction.
/// </summary>
public interface IListingLifecycle
{
    /// <summary>Activate, complete or terminate a contract and move the listing accordingly.</summary>
    Task<ListingStatus> ApplyContractAsync(ContractEntity contract, ContractAction action, CancellationToken ct);
    Task<ListingStatus> AcceptRequestAsync(RequestEntity request, int actorId, string? note, CancellationToken ct);
    Task<ListingStatus> CloseRequestAsync(RequestEntity request, RequestAction action, int actorId, string? note, CancellationToken ct);
    /// <summary>Records a completed sale: the contract becomes Completed and the listing Sold, in one transaction.</summary>
    Task<ListingStatus> CompleteSaleAsync(ContractEntity contract, DateOnly transactionDate, CancellationToken ct);
}

public sealed class ListingLifecycle(IAppDbContext ctx, TimeProvider time) : IListingLifecycle
{
    public async Task<ListingStatus> AcceptRequestAsync(RequestEntity request, int actorId, string? note, CancellationToken ct)
    {
        var listing = request.Listing;
        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);

        var accepted = RequestStatusRules.Apply(request.Status, RequestAction.Accept)
            ?? throw Problems.Invalid("status", "Prihvatiti se može samo zahtjev na čekanju.");
        var reserved = ListingStatusRules.Next(listing.Status, ListingEvent.RequestAccepted)
            ?? throw Problems.Invalid("status", "Zahtjev se može prihvatiti samo za aktivan oglas.");

        if (RequestPeriodRules.StartHasPassed(listing.ListingType, request.DesiredStartDate, today))
            throw Problems.Invalid("status", "Željeni početak najma je prošao. Odbijte zahtjev, podnosilac može poslati novi.");

        var conflict = await ctx.FindContractConflictAsync(
            listing.PropertyId, ContractTypes.For(listing.ListingType),
            request.DesiredStartDate, request.DesiredEndDate, excludeContractId: 0, ct);
        if (conflict is not null) throw Problems.Conflict(conflict);

        var now = time.GetUtcNow().UtcDateTime;
        request.Status = accepted;
        request.RespondedAtUtc = now;
        request.RespondedById = actorId;
        request.ResponseNote = note.TrimToNull();

        var others = await ctx.Requests
            .Where(r => r.ListingId == listing.Id && r.Id != request.Id && !r.IsDeleted && r.Status == RequestStatus.Pending)
            .ToListAsync(ct);
        foreach (var other in others)
        {
            other.Status = RequestStatus.Rejected;
            other.RespondedAtUtc = now;
            other.RespondedById = actorId;
            other.ResponseNote = "Vlasnik je prihvatio drugi zahtjev.";
        }

        listing.Status = reserved;
        return listing.Status;
    }

    public async Task<ListingStatus> CloseRequestAsync(
        RequestEntity request, RequestAction action, int actorId, string? note, CancellationToken ct)
    {
        var listing = request.Listing;

        var next = RequestStatusRules.Apply(request.Status, action)
            ?? throw Problems.Invalid("status", "Zahtjev u trenutnom statusu se ne može promijeniti.");

        if (request.Status == RequestStatus.Accepted)
        {
            if (listing.Status != ListingStatus.Reserved)
                throw Problems.Invalid("status", "Proces je u toku ili završen i zahtjev se više ne može promijeniti.");

            var contract = await ctx.Contracts.FirstOrDefaultAsync(
                c => c.RequestId == request.Id && !c.IsDeleted
                  && (c.Status == ContractStatus.Draft || c.Status == ContractStatus.Active), ct);

            if (contract?.Status == ContractStatus.Active)
                throw Problems.Invalid("status", "Ugovor je aktivan. Prvo raskinite ugovor.");
            if (contract is not null) contract.Status = ContractStatus.Terminated; 

            listing.Status = ListingStatusRules.Next(listing.Status, ListingEvent.ReservationReleased) ?? Inconsistent();
        }

        request.Status = next;

            
        if (action == RequestAction.Reject)
        {
            request.RespondedAtUtc = time.GetUtcNow().UtcDateTime;
            request.RespondedById = actorId;
            request.ResponseNote = note.TrimToNull();
        }
        return listing.Status;
    }



    public async Task<ListingStatus> ApplyContractAsync(ContractEntity contract, ContractAction action, CancellationToken ct)
    {
        var request = contract.Request;
        var listing = request.Listing;
        var type = contract.ContractType;
        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);

        var next = ContractStatusRules.Apply(contract.Status, action)
            ?? throw Problems.Invalid("status", "Ta radnja nije dozvoljena za ugovor u trenutnom statusu.");

        if (type != ContractTypeFor(listing.ListingType))
            throw Problems.Invalid("contractType", "Tip ugovora ne odgovara tipu oglasa.");

        switch (action)
        {
            case ContractAction.Activate:
                if (request.Status != RequestStatus.Accepted)
                    throw Problems.Invalid("status", "Ugovor se može aktivirati samo uz prihvaćen zahtjev.");

                await ctx.EnsureNoConflictingContractAsync(
                    listing.PropertyId, type, contract.StartDate, contract.EndDate, contract.Id, ct);

                if (type == ContractType.Rent)
                    listing.Status = ListingStatusRules.Next(listing.Status, ListingEvent.RentalStarted) ?? Inconsistent();
                else if (listing.Status != ListingStatus.Reserved)
                    Inconsistent(); 
                if (type == ContractType.Rent) await EnsureInstallmentsAsync(contract, ct);
                break;

            case ContractAction.Complete:
                if (type == ContractType.Sale)
                    throw Problems.Invalid("status", "Kupoprodaja se završava evidentiranjem prodaje (POST /api/sales/{id}/complete).");

                if (contract.EndDate is null || contract.EndDate > today)
                    throw Problems.Invalid("status", "Najam još traje. Za raniji prekid koristite raskid ugovora.");

                listing.Status = ListingStatusRules.Next(listing.Status, ListingEvent.RentalEnded) ?? Inconsistent();
                contract.CompletedOn = today;
                break;

            case ContractAction.Terminate:
                if (contract.Status == ContractStatus.Active && type == ContractType.Rent)
                {
                    listing.Status = ListingStatusRules.Next(listing.Status, ListingEvent.RentalEnded) ?? Inconsistent();
                }
                else
                {
                    listing.Status = ListingStatusRules.Next(listing.Status, ListingEvent.ReservationReleased) ?? Inconsistent();
                    request.Status = RequestStatus.Cancelled;
                }
                if (type == ContractType.Rent) await CancelFutureInstallmentsAsync(contract, today, ct);
                break;
        }

        contract.Status = next;
        return listing.Status;
    }

    private static ContractType ContractTypeFor(ListingType type) =>
        type == ListingType.Rent ? ContractType.Rent : ContractType.Sale;

    private static ListingStatus Inconsistent() =>
        throw Problems.Invalid("status", "Status oglasa ne odgovara statusu ugovora. Obratite se administratoru.");

    public async Task<ListingStatus> CompleteSaleAsync(ContractEntity contract, DateOnly transactionDate, CancellationToken ct)
    {
        var request = contract.Request;
        var listing = request.Listing;
        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);

        if (contract.ContractType != ContractType.Sale || listing.ListingType != ListingType.Sale)
            throw Problems.Invalid("status", "Ovo nije ugovor o kupoprodaji.");

        var next = ContractStatusRules.Apply(contract.Status, ContractAction.Complete)
            ?? throw Problems.Invalid("status", "Prodaju je moguće evidentirati samo za aktivan ugovor. Prvo aktivirajte ugovor.");

        if (request.Status != RequestStatus.Accepted)
            throw Problems.Invalid("status", "Zahtjev za kupovinu nije prihvaćen.");

        var problems = SaleTermsRules.ValidateTransactionDate(
            transactionDate, DateOnly.FromDateTime(request.CreatedAtUtc), today);
        if (problems.Count > 0)
            throw new FluentValidation.ValidationException(
                problems.Select(p => new FluentValidation.Results.ValidationFailure(p.Field, p.Message)));

        var paid = await ctx.Transactions
            .Where(t => t.ContractId == contract.Id && !t.IsDeleted
                     && t.Purpose == TransactionPurpose.Sale && t.Status == TransactionStatus.Completed)
            .SumAsync(t => t.OriginalAmount, ct);

        paid -= await ctx.Refunds
            .Where(r => !r.IsDeleted && r.Status == RefundStatus.Completed
                     && r.Transaction.ContractId == contract.Id && r.Transaction.Purpose == TransactionPurpose.Sale)
            .SumAsync(r => r.ContractAmount, ct);

        if (!PaymentMath.IsCovered(contract.Amount, paid))
        {
            var code = await ctx.Currencies.Where(c => c.Id == contract.CurrencyId).Select(c => c.Code).FirstAsync(ct);
            throw Problems.Invalid("status",
                $"Dogovorena cijena nije u potpunosti uplaćena (potvrđeno {ContractTexts.Money(paid, code)} od {ContractTexts.Money(contract.Amount, code)}). " +
                "Evidentirajte uplate prije završetka prodaje.");
        }

        var conflict = await ctx.FindContractConflictAsync(
            listing.PropertyId, ContractType.Sale, null, null, contract.Id, ct);
        if (conflict is not null) throw Problems.Conflict(conflict);

        var sold = ListingStatusRules.Next(listing.Status, ListingEvent.SaleCompleted) ?? Inconsistent();

        contract.Status = next;
        contract.CompletedOn = transactionDate;
        listing.Status = sold;   
        return listing.Status;
    }

    /// <summary>Creates the monthly installments when the rental starts (nothing is created twice).</summary>
    private async Task EnsureInstallmentsAsync(ContractEntity contract, CancellationToken ct)
    {
        if (contract.EndDate is not { } end) return;
        if (await ctx.RentInstallments.AnyAsync(i => i.ContractId == contract.Id && !i.IsDeleted, ct)) return;

        foreach (var due in InstallmentSchedule.DueDates(contract.StartDate, end))
            ctx.RentInstallments.Add(new RentInstallmentEntity
            {
                ContractId = contract.Id,
                DueDate = due,
                Amount = contract.Amount,
                CurrencyId = contract.CurrencyId,
                Status = InstallmentStatus.Unpaid
            });
    }

    /// <summary>
    /// After a termination the installments that were not due yet are cancelled, unless a payment is already
    /// recorded for them. Overdue installments stay unpaid: that money is still owed.
    /// </summary>
    private async Task CancelFutureInstallmentsAsync(ContractEntity contract, DateOnly today, CancellationToken ct)
    {
        var future = await ctx.RentInstallments
            .Where(i => i.ContractId == contract.Id && !i.IsDeleted
                     && i.Status == InstallmentStatus.Unpaid && i.DueDate > today
                     && !ctx.Transactions.Any(t => t.InstallmentId == i.Id && !t.IsDeleted && t.Status != TransactionStatus.Failed))
            .ToListAsync(ct);

        foreach (var installment in future) installment.Status = InstallmentStatus.Cancelled;
    }
}