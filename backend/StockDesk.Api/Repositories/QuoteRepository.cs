using Microsoft.EntityFrameworkCore;
using StockDesk.Api.Models;

namespace StockDesk.Api.Repositories;

public class QuoteRepository(StockDeskDbContext db) : IQuoteRepository
{
    public async Task<IReadOnlyList<Quote>> ListAsync(CancellationToken ct) =>
        await db.Quotes.AsNoTracking().OrderBy(q => q.Market).ThenBy(q => q.Symbol).ToListAsync(ct);

    public async Task UpsertAsync(IReadOnlyCollection<Quote> quotes, CancellationToken ct)
    {
        var stored = await db.Quotes.ToListAsync(ct);
        foreach (var quote in quotes)
        {
            var existing = stored.FirstOrDefault(q => q.Symbol == quote.Symbol && q.Market == quote.Market);
            if (existing is null)
            {
                db.Quotes.Add(quote);
                continue;
            }
            existing.Price = quote.Price;
            existing.PreviousClose = quote.PreviousClose;
            existing.Currency = quote.Currency;
            existing.AsOf = quote.AsOf;
            existing.IsStub = quote.IsStub;
            existing.IsStale = false;
        }
        await db.SaveChangesAsync(ct);
    }

    public async Task MarkStaleAsync(Market market, IReadOnlyCollection<string> symbols, CancellationToken ct)
    {
        var rows = await db.Quotes.Where(q => q.Market == market && symbols.Contains(q.Symbol)).ToListAsync(ct);
        foreach (var row in rows)
            row.IsStale = true;
        await db.SaveChangesAsync(ct);
    }
}
