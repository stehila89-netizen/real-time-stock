using StockDesk.Api.Dtos;
using StockDesk.Api.Parsers;

namespace StockDesk.Api.Services;

public interface IImportService
{
    /// <summary>
    /// Parses and, only if the file has no errors, stores it. The result's Errors list says whether
    /// anything was imported: a non-empty list means nothing was written.
    /// </summary>
    Task<ImportResultDto> ImportAsync(string fileName, Stream file, ImportFormat? format, CancellationToken ct);
}
