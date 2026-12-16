using StockDesk.Api.Models;

namespace StockDesk.Api.Services;

public interface IMarketCalendarService
{
    /// <summary>True during the regular session of this market at this moment.</summary>
    bool IsOpen(Market market, DateTimeOffset nowUtc);

    /// <summary>The most recent closing moment at or before <paramref name="nowUtc"/>, or null if unknown.</summary>
    DateTimeOffset? LastCloseUtc(Market market, DateTimeOffset nowUtc);
}
