namespace StockDesk.Api.Dtos;

/// <summary>
/// The portfolio in numbers. Totals per currency are always available; the combined ILS figures and the
/// exposure need the manual rate Fx:UsdIls when both currencies are held, and are null/empty without it.
/// </summary>
public record PortfolioDto(
    DateTimeOffset AsOf,
    int PositionCount,
    int PositionsWithoutPrice,
    IReadOnlyList<CurrencyTotalDto> Totals,
    decimal? TotalValueIls,
    decimal? TotalDayPnlIls,
    decimal? FxUsdIls,
    bool FxMissing,
    bool HasStubQuotes,
    bool HasStaleQuotes,
    DateTimeOffset? OldestQuoteAsOf,
    ExposureDto Exposure);

/// <summary>One entry per native currency, in that currency (no conversion).</summary>
public record CurrencyTotalDto(string Currency, decimal Value, decimal DayPnl);

public record ExposureDto(
    IReadOnlyList<ExposureItemDto> Stock,
    IReadOnlyList<ExposureItemDto> Sector,
    IReadOnlyList<ExposureItemDto> Country,
    IReadOnlyList<ExposureItemDto> Currency);

/// <summary>Percent of the combined portfolio value (0-100). Key "unknown" means the sector or country is not set.</summary>
public record ExposureItemDto(string Key, decimal Percent);
