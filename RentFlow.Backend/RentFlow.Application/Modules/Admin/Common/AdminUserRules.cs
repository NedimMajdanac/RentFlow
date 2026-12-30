namespace RentFlow.Application.Modules.Admin.Common;

public static class AdminUserRules
{
    public const int MaxPageSize = AdminPaging.MaxPageSize;
    public const int MaxPageNumber = AdminPaging.MaxPageNumber;
    public static int Skip(int pageNumber, int pageSize) => AdminPaging.Skip(pageNumber, pageSize);

    public static string FullName(string? firstname, string? lastname)
        => $"{firstname} {lastname}".Trim();

    /// <summary>A city that was not entered is shown as "no city", not as an empty string.</summary>
    public static string? CityOrNull(string? city)
        => string.IsNullOrWhiteSpace(city) ? null : city.Trim();
}