using StockDesk.Api.Dtos;
using StockDesk.Api.Models;
using StockDesk.Api.Repositories;

namespace StockDesk.Api.Services;

public class QuoteService(IQuoteRepository quotes) : IQuoteService
{
    public async Task<IReadOnlyList<QuoteDto>> ListAsync(CancellationToken ct) =>
        (await quotes.ListAsync(ct)).Select(ToDto).ToList();

    public static QuoteDto ToDto(Quote q) => new(
        q.Symbol, q.Market.ToString(), q.Price, q.PreviousClose, DayChangePercent(q),
        q.Currency.ToString(), q.AsOf, q.IsStub, q.IsStale);

    public static decimal DayChangePercent(Quote q) =>
        q.PreviousClose > 0 ? Math.Round((q.Price - q.PreviousClose) / q.PreviousClose * 100m, 4) : 0m;
}
