using StockDesk.Api.Models;

namespace StockDesk.Api.Options;

/// <summary>Trading schedule per market. Read from config, never hardcoded, so a schedule change is a config change.</summary>
public class MarketCalendarOptions
{
    public const string Section = "MarketCalendar";

    public Dictionary<Market, MarketScheduleOptions> Markets { get; set; } = [];
}

public class MarketScheduleOptions
{
    /// <summary>Windows time zone id, for example "Israel Standard Time" or "Eastern Standard Time".</summary>
    public string TimeZoneId { get; set; } = "UTC";

    public List<DayOfWeek> TradingDays { get; set; } = [];

    /// <summary>Local time the regular session opens.</summary>
    public TimeOnly Open { get; set; }

    /// <summary>Local time the regular session closes.</summary>
    public TimeOnly Close { get; set; }

    /// <summary>A different closing time on a weekday (TASE closes earlier on Friday). Early closes on a date win over this.</summary>
    public List<DayCloseOptions> DayCloses { get; set; } = [];

    /// <summary>Full-day closures (local dates).</summary>
    public List<DateOnly> Holidays { get; set; } = [];

    /// <summary>Shortened days. A list, because the config binder cannot bind a dictionary keyed by date.</summary>
    public List<EarlyCloseOptions> EarlyCloses { get; set; } = [];
}

public class DayCloseOptions
{
    public DayOfWeek Day { get; set; }
    public TimeOnly Close { get; set; }
}

public class EarlyCloseOptions
{
    public DateOnly Date { get; set; }
    public TimeOnly Close { get; set; }
}
