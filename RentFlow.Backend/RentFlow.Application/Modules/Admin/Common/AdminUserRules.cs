namespace RentFlow.Application.Modules.Admin.Common;

public static class AdminUserRules
{
    public const int MaxPageSize = 50;

    /// <summary>A bound on the page number, so (page - 1) * size can never overflow an int.</summary>
    public const int MaxPageNumber = 100_000;

    /// <summary>The number of users on the earlier pages. Never overflows, whatever the input.</summary>
    public static int Skip(int pageNumber, int pageSize)
        => (int)Math.Min((long)Math.Max(pageNumber - 1, 0) * Math.Max(pageSize, 0), int.MaxValue);

    public static string FullName(string? firstname, string? lastname)
        => $"{firstname} {lastname}".Trim();

    /// <summary>A city that was not entered is shown as "no city", not as an empty string.</summary>
    public static string? CityOrNull(string? city)
        => string.IsNullOrWhiteSpace(city) ? null : city.Trim();
}