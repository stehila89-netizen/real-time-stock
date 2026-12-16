using Microsoft.Extensions.Options;
using StockDesk.Api.Models;
using StockDesk.Api.Options;

namespace StockDesk.Api.Services;

/// <summary>
/// One calendar per market. Time zones go through <see cref="TimeZoneInfo"/>, never a fixed UTC offset:
/// Israel and New York switch daylight saving on different dates.
/// </summary>
public class MarketCalendarService(IOptions<MarketCalendarOptions> options) : IMarketCalendarService
{
    private const int LookBackDays = 14;

    public bool IsOpen(Market market, DateTimeOffset nowUtc)
    {
        if (!TryGetSchedule(market, out var schedule, out var zone))
            return false;

        var date = LocalDate(nowUtc, zone);
        if (!IsTradingDay(schedule, date))
            return false;

        var open = ToUtc(date, schedule.Open, zone);
        var close = ToUtc(date, CloseTime(schedule, date), zone);
        return nowUtc >= open && nowUtc < close;
    }

    public DateTimeOffset? LastCloseUtc(Market market, DateTimeOffset nowUtc)
    {
        if (!TryGetSchedule(market, out var schedule, out var zone))
            return null;

        var today = LocalDate(nowUtc, zone);
        for (var back = 0; back <= LookBackDays; back++)
        {
            var date = today.AddDays(-back);
            if (!IsTradingDay(schedule, date))
                continue;
            var close = ToUtc(date, CloseTime(schedule, date), zone);
            if (close <= nowUtc)
                return close;
        }
        return null;
    }

    private bool TryGetSchedule(Market market, out MarketScheduleOptions schedule, out TimeZoneInfo zone)
    {
        zone = TimeZoneInfo.Utc;
        if (!options.Value.Markets.TryGetValue(market, out schedule!))
            return false;
        zone = TimeZoneInfo.FindSystemTimeZoneById(schedule.TimeZoneId);
        return true;
    }

    private static bool IsTradingDay(MarketScheduleOptions schedule, DateOnly date) =>
        schedule.TradingDays.Contains(date.DayOfWeek) && !schedule.Holidays.Contains(date);

    private static TimeOnly CloseTime(MarketScheduleOptions schedule, DateOnly date) =>
        schedule.EarlyCloses.FirstOrDefault(e => e.Date == date)?.Close
        ?? schedule.DayCloses.FirstOrDefault(d => d.Day == date.DayOfWeek)?.Close
        ?? schedule.Close;

    private static DateOnly LocalDate(DateTimeOffset nowUtc, TimeZoneInfo zone) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(nowUtc, zone).DateTime);

    private static DateTimeOffset ToUtc(DateOnly date, TimeOnly time, TimeZoneInfo zone)
    {
        var local = DateTime.SpecifyKind(date.ToDateTime(time), DateTimeKind.Unspecified);
        return new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(local, zone), TimeSpan.Zero);
    }
}
