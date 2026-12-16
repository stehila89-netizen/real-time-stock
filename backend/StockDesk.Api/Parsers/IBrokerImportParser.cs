using StockDesk.Api.Models;

namespace StockDesk.Api.Parsers;

/// <summary>A file layout the app can read. A format is a layout, not a broker.</summary>
public enum ImportFormat { GenericCsv }

/// <summary>What a file contains.</summary>
public enum ImportKind { Positions, Trades }

/// <summary>A problem in one row. Line is 1-based in the file; 1 is the header.</summary>
public record ImportRowError(int Line, string Message);

/// <summary>Everything a parser found. If Errors is not empty, nothing may be saved.</summary>
public record ParseResult(
    ImportKind? Kind,
    IReadOnlyList<Position> Positions,
    IReadOnlyList<Trade> Trades,
    IReadOnlyList<ImportRowError> Errors);

/// <summary>One implementation per file layout. Parsers only read; they never save and never log row contents.</summary>
public interface IBrokerImportParser
{
    ImportFormat Format { get; }

    /// <summary>True when the file name and the first bytes look like this layout.</summary>
    bool CanParse(string fileName, ReadOnlySpan<byte> head);

    /// <summary>Reads the whole file. Bad data becomes Errors; it never throws.</summary>
    Task<ParseResult> ParseAsync(Stream file, CancellationToken ct);
}
