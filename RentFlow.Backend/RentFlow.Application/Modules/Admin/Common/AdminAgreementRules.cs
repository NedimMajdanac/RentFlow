namespace RentFlow.Application.Modules.Admin.Common;

public static class AdminAgreementRules
{
    /// <summary>Merges the counts of one grouped query into one number per contract.</summary>
    public static Dictionary<int, int> ToCounts(IEnumerable<(int ContractId, int Count)> grouped)
        => grouped.GroupBy(g => g.ContractId).ToDictionary(g => g.Key, g => g.Sum(x => x.Count));

    /// <summary>A contract without any related record has no entry, so its count is zero.</summary>
    public static int CountFor(IReadOnlyDictionary<int, int> counts, int contractId)
        => counts.TryGetValue(contractId, out var n) ? n : 0;
}