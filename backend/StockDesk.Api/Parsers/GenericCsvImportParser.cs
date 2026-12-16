using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using StockDesk.Api.Models;

namespace StockDesk.Api.Parsers;

/// <summary>
/// The StockDesk generic CSV: UTF-8 (BOM allowed), comma-separated, "." decimal, no thousands separators,
/// ISO 8601 dates with an offset, prices in the stated currency's main unit (never agorot).
/// Two layouts, told apart by the header: positions (has avg_buy_price) and trades (has external_id).
/// </summary>
public sealed partial class GenericCsvImportParser : IBrokerImportParser
{
    public const int MaxRows = 10_000;

    private static readonly string[] PositionColumns = ["broker", "symbol", "market", "quantity", "avg_buy_price", "currency"];
    private static readonly string[] TradeColumns = ["broker", "symbol", "market", "side", "quantity", "price", "currency", "executed_at", "external_id"];

    [GeneratedRegex(@"^[A-Z0-9][A-Z0-9._-]{0,19}$")]
    private static partial Regex SymbolPattern();

    [GeneratedRegex(@"(Z|[+-]\d{2}:\d{2})$", RegexOptions.IgnoreCase)]
    private static partial Regex OffsetPattern();

    public ImportFormat Format => ImportFormat.GenericCsv;

    public bool CanParse(string fileName, ReadOnlySpan<byte> head)
    {
        if (!fileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase)) return false;
        var text = Encoding.UTF8.GetString(head).TrimStart('﻿').ToLowerInvariant();
        return text.StartsWith("broker,symbol,market,", StringComparison.Ordinal);
    }

    public async Task<ParseResult> ParseAsync(Stream file, CancellationToken ct)
    {
        string text;
        try
        {
            using var buffer = new MemoryStream();
            await file.CopyToAsync(buffer, ct);
            text = new UTF8Encoding(false, true).GetString(buffer.GetBuffer(), 0, (int)buffer.Length);
        }
        catch (DecoderFallbackException)
        {
            return Fail(1, "הקובץ אינו בקידוד UTF-8. שמור אותו מחדש כ-CSV UTF-8 ונסה שוב");
        }
        if (text.Length > 0 && text[0] == '﻿') text = text[1..];

        var errors = new List<ImportRowError>();
        var records = CsvRecordReader.Read(text).Where(r => !IsBlank(r)).ToList();
        if (records.Count == 0) return Fail(1, "הקובץ ריק");

        var header = records[0];
        if (header.Error is not null) return Fail(header.Line, header.Error);
        var columns = header.Fields.Select(h => h.Trim().ToLowerInvariant()).ToArray();
        var index = new Dictionary<string, int>();
        for (var c = 0; c < columns.Length; c++) index.TryAdd(columns[c], c);

        ImportKind kind;
        string[] required;
        if (index.ContainsKey("avg_buy_price")) { kind = ImportKind.Positions; required = PositionColumns; }
        else if (index.ContainsKey("external_id")) { kind = ImportKind.Trades; required = TradeColumns; }
        else return Fail(header.Line, "כותרת הקובץ לא מזוהה. צפוי קובץ פוזיציות (avg_buy_price) או עסקאות (external_id)");

        var missing = required.Where(c => !index.ContainsKey(c)).ToList();
        if (missing.Count > 0) return Fail(header.Line, "חסרות עמודות: " + string.Join(", ", missing));

        var positions = new List<Position>();
        var trades = new List<Trade>();
        var seen = new Dictionary<string, int>();
        var rows = 0;

        foreach (var record in records.Skip(1))
        {
            var line = record.Line;
            if (record.Error is not null)
            {
                errors.Add(new ImportRowError(line, record.Error));
                continue;
            }
            if (record.Fields.Length != columns.Length)
            {
                errors.Add(new ImportRowError(line, $"מספר העמודות בשורה ({record.Fields.Length}) שונה מהכותרת ({columns.Length})"));
                continue;
            }
            string Get(string column) => index.TryGetValue(column, out var i) ? record.Fields[i].Trim() : "";
            if (++rows > MaxRows)
            {
                errors.Add(new ImportRowError(line, $"הקובץ ארוך מדי (מעל {MaxRows} שורות)"));
                break;
            }

            var before = errors.Count;
            void Err(string message) => errors.Add(new ImportRowError(line, message));

            var broker = ParseEnum<Broker>(Get("broker"), "ברוקר", Err);
            var market = ParseEnum<Market>(Get("market"), "שוק", Err);
            var currency = ParseEnum<Currency>(Get("currency"), "מטבע", Err);
            var symbol = Get("symbol").ToUpperInvariant();
            if (symbol.Length == 0) Err("חסר סימול (symbol)");
            else if (!SymbolPattern().IsMatch(symbol)) Err($"סימול לא תקין: '{symbol}'");

            if (market is { } m && currency is { } c && ((m == Market.Tase) != (c == Currency.Ils)))
                Err($"השוק והמטבע אינם תואמים: {m} עם {c} (Tase צריך Ils, Us צריך Usd)");

            var quantity = ParseNumber(Get("quantity"), "כמות", 6, Err);
            if (quantity is <= 0) Err("הכמות חייבת להיות גדולה מ-0");

            if (kind == ImportKind.Positions)
            {
                var price = ParseNumber(Get("avg_buy_price"), "מחיר קנייה ממוצע", 4, Err);
                if (price is < 0) Err("המחיר לא יכול להיות שלילי");
                var sector = Optional(Get("sector"), "סקטור", Err);
                var country = Optional(Get("country"), "מדינה", Err);

                if (errors.Count == before && broker is { } b && market is { } mk)
                {
                    var key = $"{b}|{symbol}|{mk}";
                    if (seen.TryGetValue(key, out var first)) Err($"שורה כפולה (הפוזיציה כבר מופיעה בשורה {first})");
                    else
                    {
                        seen[key] = line;
                        positions.Add(new Position
                        {
                            Broker = b,
                            Symbol = symbol,
                            Market = mk,
                            Quantity = quantity!.Value,
                            AvgBuyPrice = price!.Value,
                            Currency = currency!.Value,
                            Sector = sector,
                            Country = country,
                        });
                    }
                }
            }
            else
            {
                var side = ParseEnum<TradeSide>(Get("side"), "כיוון (side)", Err);
                var price = ParseNumber(Get("price"), "מחיר", 4, Err);
                if (price is < 0) Err("המחיר לא יכול להיות שלילי");
                var externalId = Get("external_id");
                if (externalId.Length == 0) Err("חסר מזהה חיצוני (external_id)");
                else if (externalId.Length > 64) Err("המזהה החיצוני ארוך מ-64 תווים");
                var executedAt = ParseDate(Get("executed_at"), Err);

                if (errors.Count == before && broker is { } b && market is { } mk)
                {
                    var key = $"{b}|{externalId}";
                    if (seen.TryGetValue(key, out var first)) Err($"שורה כפולה (המזהה כבר מופיע בשורה {first})");
                    else
                    {
                        seen[key] = line;
                        trades.Add(new Trade
                        {
                            Broker = b,
                            Symbol = symbol,
                            Market = mk,
                            Side = side!.Value,
                            Quantity = quantity!.Value,
                            Price = price!.Value,
                            Currency = currency!.Value,
                            ExecutedAt = executedAt!.Value,
                            ExternalId = externalId,
                        });
                    }
                }
            }
        }

        if (rows == 0 && errors.Count == 0) errors.Add(new ImportRowError(header.Line, "הקובץ לא מכיל שורות נתונים"));
        var ordered = errors.OrderBy(e => e.Line).ToList();
        return new ParseResult(kind, ordered.Count == 0 ? positions : [], ordered.Count == 0 ? trades : [], ordered);
    }

    private static bool IsBlank(CsvRecord record) =>
        record.Error is null && record.Fields.All(f => f.Trim().Length == 0);

    private static ParseResult Fail(int line, string message) =>
        new(null, [], [], [new ImportRowError(line, message)]);

    private static T? ParseEnum<T>(string value, string label, Action<string> err) where T : struct, Enum
    {
        foreach (var name in Enum.GetNames<T>())
            if (string.Equals(name, value, StringComparison.OrdinalIgnoreCase)) return Enum.Parse<T>(name);
        err(value.Length == 0
            ? $"חסר ערך ב{label}"
            : $"{label} לא מוכר: '{value}' (מותר: {string.Join(", ", Enum.GetNames<T>())})");
        return null;
    }

    private static decimal? ParseNumber(string value, string label, int maxDecimals, Action<string> err)
    {
        if (value.Length == 0) { err($"חסר ערך ב{label}"); return null; }
        if (!decimal.TryParse(value, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number))
        {
            err($"{label}: '{value}' אינו מספר תקין (נקודה עשרונית, בלי פסיקים)");
            return null;
        }
        if (Math.Abs(number) >= 1_000_000_000_000m) { err($"{label}: המספר גדול מדי"); return null; }
        var scale = (decimal.GetBits(number)[3] >> 16) & 0xFF;
        if (scale > maxDecimals) { err($"{label}: מקסימום {maxDecimals} ספרות אחרי הנקודה"); return null; }
        return number;
    }

    private static DateTimeOffset? ParseDate(string value, Action<string> err)
    {
        if (value.Length == 0) { err("חסר תאריך ביצוע (executed_at)"); return null; }
        if (!OffsetPattern().IsMatch(value)
            || !DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            err($"תאריך ביצוע לא תקין: '{value}' (פורמט ISO עם אזור זמן, למשל 2026-03-02T09:45:00+02:00)");
            return null;
        }
        return date;
    }

    private static string? Optional(string value, string label, Action<string> err)
    {
        if (value.Length == 0) return null;
        if (value.Length > 100) { err($"{label}: ארוך מ-100 תווים"); return null; }
        return value;
    }
}
