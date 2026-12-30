namespace RentFlow.Application.Modules.Admin.Common;

public static class AdminPaging
{
    public const int MaxPageSize = 50;

    /// <summary>A bound on the page number, so (page - 1) * size can never overflow an int.</summary>
    public const int MaxPageNumber = 100_000;

    /// <summary>The number of rows on the earlier pages. Never overflows, whatever the input.</summary>
    public static int Skip(int pageNumber, int pageSize)
        => (int)Math.Min((long)Math.Max(pageNumber - 1, 0) * Math.Max(pageSize, 0), int.MaxValue);
}