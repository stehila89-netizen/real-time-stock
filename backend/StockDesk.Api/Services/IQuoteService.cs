using StockDesk.Api.Dtos;

namespace StockDesk.Api.Services;

public interface IQuoteService
{
    Task<IReadOnlyList<QuoteDto>> ListAsync(CancellationToken ct);
}
