namespace Fixora.Support;

public static class Clock
{
    public static DateTime? TestNow { get; set; }

    public static TimeZoneInfo Zone { get; set; } = TimeZoneInfo.Local;

    private static DateTime _setAt = DateTime.Now;

    public static void SetTestNow(DateTime? now)
    {
        TestNow = now;
        _setAt = DateTime.Now;
    }

    public static DateTime Now()
    {
        var now = TestNow ?? TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Zone);
        return new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, now.Second);
    }

    public static DateTime Today()
    {
        return Now().Date;
    }

    public static long Timestamp()
    {
        return new DateTimeOffset(Now()).ToUnixTimeSeconds();
    }
}
