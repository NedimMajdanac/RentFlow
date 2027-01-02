namespace RentFlow.Application.Modules.Activity.Common;

public static class ActivityRules
{
    public const int MaxDescriptionLength = 500;
    public const int MinSearchLength = 2;
    public const int MaxSearchLength = 100;
    public const int MaxOffsetMinutes = 14 * 60;

    /// <summary>A description that fits the column; a longer one is cut and ends with an ellipsis.</summary>
    public static string Truncate(string? text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        return text.Length <= MaxDescriptionLength ? text : string.Concat(text.AsSpan(0, MaxDescriptionLength - 1), "…");
    }

    public static string? ValidateRange(DateOnly? from, DateOnly? to)
        => from is { } f && to is { } t && t < f ? "Krajnji datum ne može biti prije početnog." : null;

    /// <summary>
    /// The moments (UTC) between which a day filter looks: from the start of the first day to the start of the day after
    /// the last one (exclusive). The days are the person's own days: the offset is how far ahead of UTC they are in
    /// minutes (Bosnia: 60 or 120). An open end stays open.
    /// </summary>
    public static (DateTime? FromUtc, DateTime? ToUtcExclusive) DayRange(DateOnly? from, DateOnly? to, int offsetMinutes)
    {
        var offset = TimeSpan.FromMinutes(Math.Clamp(offsetMinutes, -MaxOffsetMinutes, MaxOffsetMinutes));

        DateTime? start = from is { } f ? Shift(f.ToDateTime(TimeOnly.MinValue), offset) : null;
        DateTime? end = to is { } t && t != DateOnly.MaxValue ? Shift(t.AddDays(1).ToDateTime(TimeOnly.MinValue), offset) : null;

        return (start, end);
    }

    /// <summary>Local midnight minus the offset from UTC is the same moment in UTC. It is clamped, never overflowing.</summary>
    private static DateTime Shift(DateTime localMidnight, TimeSpan offset)
    {
        if (offset > TimeSpan.Zero && localMidnight - DateTime.MinValue < offset) return DateTime.SpecifyKind(DateTime.MinValue, DateTimeKind.Utc);
        if (offset < TimeSpan.Zero && DateTime.MaxValue - localMidnight < -offset) return DateTime.SpecifyKind(DateTime.MaxValue, DateTimeKind.Utc);
        return DateTime.SpecifyKind(localMidnight - offset, DateTimeKind.Utc);
    }
}