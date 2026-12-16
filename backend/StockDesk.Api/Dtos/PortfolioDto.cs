namespace StockDesk.Api.Dtos;

public record PortfolioDto(
    DateTimeOffset AsOf,
    int PositionCount,
    IReadOnlyList<CurrencyTotalDto> Totals,
    ExposureDto Exposure);

/// <summary>One entry per native currency; no conversion in the setup plan.</summary>
public record CurrencyTotalDto(string Currency, decimal Value, decimal DayPnl);

public record ExposureDto(
    IReadOnlyList<ExposureItemDto> Stock,
    IReadOnlyList<ExposureItemDto> Sector,
    IReadOnlyList<ExposureItemDto> Country,
    IReadOnlyList<ExposureItemDto> Currency);

public record ExposureItemDto(string Key, decimal Percent);
