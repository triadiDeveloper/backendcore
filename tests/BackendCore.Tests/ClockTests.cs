using BackendCore.Infrastructure.Time;

namespace BackendCore.Tests;

public sealed class ClockTests
{
    private sealed class FixedTime(DateTimeOffset instant) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => instant;
    }

    [Fact]
    public void Jakarta_clock_rolls_over_and_preserves_absolute_security_instant()
    {
        var instant = new DateTimeOffset(2026, 12, 21, 18, 30, 0, TimeSpan.Zero);
        var clock = new BusinessClock(new FixedTime(instant), BusinessClock.Resolve("Asia/Jakarta"));
        Assert.Equal(new DateTime(2026, 12, 22, 1, 30, 0), clock.LocalNow);
        Assert.Equal(DateTimeKind.Unspecified, clock.LocalNow.Kind);
        Assert.Equal(TimeSpan.FromHours(7), clock.WithOffset(clock.LocalNow).Offset);
        Assert.Equal(instant, clock.WithOffset(clock.LocalNow));
        Assert.Equal(instant, clock.Instant);
    }

    [Fact]
    public void Ambiguous_and_invalid_DST_inputs_are_rejected()
    {
        var clock = new BusinessClock(TimeProvider.System, BusinessClock.Resolve("America/New_York"));
        Assert.Throws<ArgumentException>(() => clock.WithOffset(new DateTime(2026, 11, 1, 1, 30, 0)));
        Assert.Throws<ArgumentException>(() => clock.WithOffset(new DateTime(2026, 3, 8, 2, 30, 0)));
    }
}
