using BackendCore.Application.Common;

namespace BackendCore.Infrastructure.Time;

public sealed class BusinessClock(TimeProvider timeProvider, TimeZoneInfo zone) : IDateTimeProvider
{
    public DateTimeOffset Instant => timeProvider.GetUtcNow();
    public DateTime LocalNow => DateTime.SpecifyKind(TimeZoneInfo.ConvertTime(Instant, zone).DateTime, DateTimeKind.Unspecified);

    public DateTimeOffset WithOffset(DateTime localTime)
    {
        if (localTime.Kind != DateTimeKind.Unspecified || zone.IsInvalidTime(localTime) || zone.IsAmbiguousTime(localTime))
            throw new ArgumentException("Business timestamp must be unambiguous local time.");
        return new DateTimeOffset(localTime, zone.GetUtcOffset(localTime));
    }

    public static TimeZoneInfo Resolve(string id)
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
        catch (TimeZoneNotFoundException) when (id == "Asia/Jakarta")
        { return TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time"); }
    }
}
