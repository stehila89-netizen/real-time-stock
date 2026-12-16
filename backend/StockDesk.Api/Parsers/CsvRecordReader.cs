using System.Text;

namespace StockDesk.Api.Parsers;

/// <summary>One CSV record. Line is the 1-based physical line where it starts. Error is set for malformed quoting.</summary>
internal readonly record struct CsvRecord(int Line, string[] Fields, string? Error);

/// <summary>
/// A small RFC 4180 reader: comma delimiter, double-quote quoting with "" escapes, quoted fields may contain
/// commas and line breaks, LF / CRLF / CR line ends. Strict: quotes in the middle of an unquoted field, text
/// after a closing quote, and unterminated quotes are reported as errors on the record's line.
/// </summary>
internal static class CsvRecordReader
{
    public static IEnumerable<CsvRecord> Read(string text)
    {
        var fields = new List<string>();
        var field = new StringBuilder();
        var line = 1;
        var recordLine = 1;
        var inQuotes = false;
        var fieldWasQuoted = false;
        string? error = null;
        var i = 0;

        while (i < text.Length)
        {
            var ch = text[i];

            if (inQuotes)
            {
                if (ch == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"')
                    {
                        field.Append('"');
                        i += 2;
                        continue;
                    }
                    inQuotes = false;
                    i++;
                    if (i < text.Length && text[i] is not (',' or '\r' or '\n')) error ??= "תווים אחרי מירכאת סגירה";
                    continue;
                }
                if (ch == '\n') line++;
                field.Append(ch);
                i++;
                continue;
            }

            switch (ch)
            {
                case '"':
                    if (field.Length == 0 && !fieldWasQuoted)
                    {
                        inQuotes = true;
                        fieldWasQuoted = true;
                    }
                    else
                    {
                        error ??= "מירכאות באמצע שדה";
                        field.Append(ch);
                    }
                    i++;
                    break;
                case ',':
                    fields.Add(field.ToString());
                    field.Clear();
                    fieldWasQuoted = false;
                    i++;
                    break;
                case '\r':
                case '\n':
                    if (ch == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                    i++;
                    fields.Add(field.ToString());
                    field.Clear();
                    fieldWasQuoted = false;
                    yield return new CsvRecord(recordLine, fields.ToArray(), error);
                    fields.Clear();
                    error = null;
                    line++;
                    recordLine = line;
                    break;
                default:
                    field.Append(ch);
                    i++;
                    break;
            }
        }

        if (inQuotes)
        {
            fields.Add(field.ToString());
            yield return new CsvRecord(recordLine, fields.ToArray(), "מירכאות שלא נסגרו");
            yield break;
        }
        if (field.Length > 0 || fields.Count > 0 || fieldWasQuoted)
        {
            fields.Add(field.ToString());
            yield return new CsvRecord(recordLine, fields.ToArray(), error);
        }
    }
}
