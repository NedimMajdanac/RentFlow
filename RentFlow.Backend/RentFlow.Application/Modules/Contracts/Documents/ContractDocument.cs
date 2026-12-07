using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Contracts.Documents;

/// <summary>Everything the template needs, already loaded from the database. The template does no data access.</summary>
public sealed class ContractDocument
{
    public required ContractType Type { get; init; }
    public required string Number { get; init; }
    public required ContractStatus Status { get; init; }
    public required DateTime GeneratedAtUtc { get; init; }
    public required DateOnly DraftedOn { get; init; }          
    public required string Place { get; init; }                

    public required ContractPartyInfo FirstParty { get; init; }    
    public required ContractPartyInfo SecondParty { get; init; }   
    public required ContractPropertyInfo Property { get; init; }

    public required DateOnly StartDate { get; init; }          
    public required DateOnly? EndDate { get; init; }           
    public required decimal Amount { get; init; }              
    public required string CurrencyCode { get; init; }
    public required decimal? Deposit { get; init; }            
    public required DateOnly? CompletedOn { get; init; }       
}

public sealed class ContractPartyInfo
{
    public required string Name { get; init; }
    public required string Email { get; init; }
    public string? Phone { get; init; }
    public string? Address { get; init; }
    public string? City { get; init; }

    /// <summary>"Street 1, City", or null when neither is known.</summary>
    public string? AddressLine
    {
        get
        {
            var parts = new[] { Address, City }.Where(p => !string.IsNullOrWhiteSpace(p)).ToArray();
            return parts.Length == 0 ? null : string.Join(", ", parts);
        }
    }
}

public sealed class ContractPropertyInfo
{
    public required PropertyType PropertyType { get; init; }
    public required string Address { get; init; }
    public required string CityName { get; init; }
    public required decimal AreaM2 { get; init; }
    public decimal? PlotAreaM2 { get; init; }
    public int? Rooms { get; init; }
    public int? Bathrooms { get; init; }
    public int? Floor { get; init; }
    public int? TotalFloors { get; init; }
    public int? YearBuilt { get; init; }
    public FurnishedStatus? FurnishedStatus { get; init; }
    public PropertyCondition? Condition { get; init; }
}

public sealed class ContractPdfFile
{
    public required string FileName { get; init; }
    public required string ContentType { get; init; }
    public required byte[] Content { get; init; }
}