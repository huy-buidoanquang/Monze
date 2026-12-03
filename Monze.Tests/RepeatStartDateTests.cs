using Monze.Domain;
using Xunit;

namespace Monze.Tests;

public sealed class RepeatStartDateTests
{
    private const string Zone = "Asia/Ho_Chi_Minh";
    private static readonly DateTimeOffset Now = new(2026, 12, 2, 1, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(MeetingScheduleKind.Daily, "03/12/2026 09:00", 3)]
    [InlineData(MeetingScheduleKind.Weekly, "17/12/2026 09:00", 17)]
    public void A_repeating_schedule_starts_on_the_date_typed(MeetingScheduleKind kind, string when, int day)
    {
        Assert.True(MeetingScheduleCalculator.TryGetNext(kind, when, Zone, Now, out var next, out var error), error);

        Assert.Equal(new DateTime(2026, 12, day, 9, 0, 0), Local(next));
    }

    [Fact]
    public void A_daily_schedule_with_a_past_date_starts_at_its_next_time()
    {
        Assert.True(MeetingScheduleCalculator.TryGetNext(MeetingScheduleKind.Daily, "01/12/2026 09:00", Zone, Now, out var next, out var error), error);

        Assert.Equal(new DateTime(2026, 12, 2, 9, 0, 0), Local(next));
    }

    private static DateTime Local(DateTimeOffset instant)
        => TimeZoneInfo.ConvertTime(instant, TimeZoneInfo.FindSystemTimeZoneById(Zone)).DateTime;
}
