using Microsoft.AspNetCore.SignalR;
using StockDesk.Api.Dtos;
using StockDesk.Api.Hubs;
using StockDesk.Api.Parsers;
using StockDesk.Api.Repositories;

namespace StockDesk.Api.Services;

public class ImportService(
    IEnumerable<IBrokerImportParser> parsers,
    IPositionRepository positions,
    ITradeRepository trades,
    IHubContext<LiveHub> hub,
    IViolationNotifier violations,
    TimeProvider clock,
    ILogger<ImportService> logger) : IImportService
{
    private const int HeadBytes = 512;

    public async Task<ImportResultDto> ImportAsync(string fileName, Stream file, ImportFormat? format, CancellationToken ct)
    {
        // The file lives in memory only: it is never written to disk and its contents are never logged.
        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, ct);
        var head = buffer.GetBuffer().AsMemory(0, (int)Math.Min(buffer.Length, HeadBytes));

        var parser = parsers.FirstOrDefault(p => (format is null || p.Format == format) && p.CanParse(fileName, head.Span));
        if (parser is null)
        {
            return Failed(format ?? ImportFormat.GenericCsv, [new ImportRowError(1, "סוג הקובץ לא נתמך. יש להעלות קובץ CSV בפורמט הכללי של StockDesk")]);
        }

        buffer.Position = 0;
        var parsed = await parser.ParseAsync(buffer, ct);
        if (parsed.Errors.Count > 0 || parsed.Kind is null)
        {
            // All-or-nothing: a partial snapshot would silently delete positions from the previous import.
            logger.LogInformation("Import rejected: {ErrorCount} errors", parsed.Errors.Count);
            return Failed(parser.Format, parsed.Errors, parsed.Kind);
        }

        var positionsImported = 0;
        var tradesImported = 0;
        var tradesSkipped = 0;

        if (parsed.Kind == ImportKind.Positions)
        {
            var now = clock.GetUtcNow();
            foreach (var position in parsed.Positions) position.UpdatedAt = now;
            await positions.ReplaceForBrokersAsync(parsed.Positions.ToList(), ct);
            positionsImported = parsed.Positions.Count;
        }
        else
        {
            tradesImported = await trades.AddMissingAsync(parsed.Trades.ToList(), ct);
            tradesSkipped = parsed.Trades.Count - tradesImported;
        }

        logger.LogInformation(
            "Import finished: kind={Kind} positions={Positions} trades={Trades} skipped={Skipped}",
            parsed.Kind, positionsImported, tradesImported, tradesSkipped);

        await hub.Clients.All.SendAsync("PortfolioChanged", ct);
        if (parsed.Kind == ImportKind.Positions)
            await violations.RefreshAsync(ct);
        return new ImportResultDto(parser.Format.ToString(), parsed.Kind.ToString()!, positionsImported, tradesImported, tradesSkipped, []);
    }

    private static ImportResultDto Failed(ImportFormat format, IReadOnlyList<ImportRowError> errors, ImportKind? kind = null) =>
        new(format.ToString(), kind?.ToString() ?? "Unknown", 0, 0, 0,
            errors.Select(e => new ImportRowErrorDto(e.Line, e.Message)).ToList());
}
