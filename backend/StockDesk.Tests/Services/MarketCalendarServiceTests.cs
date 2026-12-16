using StockDesk.Api.Models;
using StockDesk.Api.Options;
using StockDesk.Api.Services;

namespace StockDesk.Tests.Services;

public class MarketCalendarServiceTests
{
    private static readonly DayOfWeek[] Weekdays = [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday];

    private static MarketCalendarService Calendar() => new(Microsoft.Extensions.Options.Options.Create(new MarketCalendarOptions
    {
        Markets =
        {
            [Market.Us] = new MarketScheduleOptions
            {
                TimeZoneId = "Eastern Standard Time",
                TradingDays = [.. Weekdays],
                Open = new TimeOnly(9, 30),
                Close = new TimeOnly(16, 0),
                Holidays = [new DateOnly(2026, 7, 3)],
                EarlyCloses = [new EarlyCloseOptions { Date = new DateOnly(2026, 11, 27), Close = new TimeOnly(13, 0) }],
            },
            [Market.Tase] = new MarketScheduleOptions
            {
                TimeZoneId = "Israel Standard Time",
                TradingDays = [.. Weekdays],
                Open = new TimeOnly(9, 59),
                Close = new TimeOnly(17, 35),
                DayCloses = [new DayCloseOptions { Day = DayOfWeek.Friday, Close = new TimeOnly(14, 0) }],
            },
        },
    }));

    private static DateTimeOffset Utc(int y, int mo, int d, int h, int mi) => new(y, mo, d, h, mi, 0, TimeSpan.Zero);

    [Fact]
    public void Us_session_follows_new_york_daylight_saving()
    {
        var c = Calendar();
        // Fri 6 Mar 2026: still EST (UTC-5), open 14:30 UTC. Mon 9 Mar: EDT started on 8 Mar (UTC-4), open 13:30 UTC.
        Assert.False(c.IsOpen(Market.Us, Utc(2026, 3, 6, 14, 29)));
        Assert.True(c.IsOpen(Market.Us, Utc(2026, 3, 6, 14, 30)));
        Assert.False(c.IsOpen(Market.Us, Utc(2026, 3, 9, 13, 29)));
        Assert.True(c.IsOpen(Market.Us, Utc(2026, 3, 9, 13, 30)));
    }

    [Fact]
    public void Us_session_closes_exactly_at_the_closing_time()
    {
        var c = Calendar();
        Assert.True(c.IsOpen(Market.Us, Utc(2026, 3, 9, 19, 59)));
        Assert.False(c.IsOpen(Market.Us, Utc(2026, 3, 9, 20, 0)));
    }

    [Fact]
    public void Tase_and_us_use_different_daylight_saving_dates()
    {
        var c = Calendar();
        // Mon 9 Mar 2026: Israel is still on winter time (UTC+2) while New York is already on summer time.
        // TASE closes 17:35 local = 15:35 UTC.
        Assert.True(c.IsOpen(Market.Tase, Utc(2026, 3, 9, 15, 34)));
        Assert.False(c.IsOpen(Market.Tase, Utc(2026, 3, 9, 15, 35)));
        // Mon 30 Mar 2026: Israel switched on 27 Mar (UTC+3), so the same local open 09:59 is 06:59 UTC.
        Assert.False(c.IsOpen(Market.Tase, Utc(2026, 3, 30, 6, 58)));
        Assert.True(c.IsOpen(Market.Tase, Utc(2026, 3, 30, 6, 59)));
        Assert.False(c.IsOpen(Market.Tase, Utc(2026, 3, 30, 14, 35)));
    }

    [Fact]
    public void Tase_closes_early_on_friday()
    {
        var c = Calendar();
        // Fri 6 Mar 2026, Israel UTC+2: Friday closes 14:00 local = 12:00 UTC, while Thursday runs to 17:35 local.
        Assert.True(c.IsOpen(Market.Tase, Utc(2026, 3, 6, 11, 59)));
        Assert.False(c.IsOpen(Market.Tase, Utc(2026, 3, 6, 12, 0)));
        Assert.True(c.IsOpen(Market.Tase, Utc(2026, 3, 5, 15, 34)));
        Assert.Equal(Utc(2026, 3, 6, 12, 0), c.LastCloseUtc(Market.Tase, Utc(2026, 3, 7, 10, 0)));
    }

    [Fact]
    public void Weekends_and_holidays_are_closed()
    {
        var c = Calendar();
        Assert.False(c.IsOpen(Market.Us, Utc(2026, 3, 14, 15, 0)));       // Saturday
        Assert.False(c.IsOpen(Market.Us, Utc(2026, 7, 3, 15, 0)));        // Friday holiday
        Assert.True(c.IsOpen(Market.Us, Utc(2026, 7, 2, 15, 0)));         // normal Thursday
    }

    [Fact]
    public void An_early_close_ends_the_session_at_the_shortened_time()
    {
        var c = Calendar();
        // Fri 27 Nov 2026, EST: 13:00 local = 18:00 UTC.
        Assert.True(c.IsOpen(Market.Us, Utc(2026, 11, 27, 17, 59)));
        Assert.False(c.IsOpen(Market.Us, Utc(2026, 11, 27, 18, 0)));
        Assert.Equal(Utc(2026, 11, 27, 18, 0), c.LastCloseUtc(Market.Us, Utc(2026, 11, 27, 19, 0)));
    }

    [Fact]
    public void Last_close_skips_weekends_and_holidays()
    {
        var c = Calendar();
        // Saturday noon: last close was Friday 13 Mar 16:00 EDT = 20:00 UTC.
        Assert.Equal(Utc(2026, 3, 13, 20, 0), c.LastCloseUtc(Market.Us, Utc(2026, 3, 14, 12, 0)));
        // Mon 6 Jul 2026 before the open: Friday 3 Jul is a holiday, so the last close is Thu 2 Jul 16:00 EDT.
        Assert.Equal(Utc(2026, 7, 2, 20, 0), c.LastCloseUtc(Market.Us, Utc(2026, 7, 6, 8, 0)));
    }

    [Fact]
    public void Last_close_is_not_in_the_future_while_the_market_is_open()
    {
        var c = Calendar();
        // Tue 10 Mar 2026 15:00 UTC, session open: last close is Monday's.
        Assert.Equal(Utc(2026, 3, 9, 20, 0), c.LastCloseUtc(Market.Us, Utc(2026, 3, 10, 15, 0)));
    }

    [Fact]
    public void An_unknown_market_is_treated_as_closed_with_no_close_time()
    {
        var empty = new MarketCalendarService(Microsoft.Extensions.Options.Options.Create(new MarketCalendarOptions()));
        Assert.False(empty.IsOpen(Market.Us, Utc(2026, 3, 9, 15, 0)));
        Assert.Null(empty.LastCloseUtc(Market.Us, Utc(2026, 3, 9, 15, 0)));
    }
}
