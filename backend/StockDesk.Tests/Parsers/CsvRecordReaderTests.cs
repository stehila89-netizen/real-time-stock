using StockDesk.Api.Parsers;

namespace StockDesk.Tests.Parsers;

public class CsvRecordReaderTests
{
    private static List<CsvRecord> Read(string text) => CsvRecordReader.Read(text).ToList();

    [Fact]
    public void Splits_fields_and_records_with_lf_crlf_and_cr()
    {
        foreach (var newline in new[] { "\n", "\r\n", "\r" })
        {
            var records = Read($"a,b{newline}c,d{newline}");
            Assert.Equal(2, records.Count);
            Assert.Equal(["a", "b"], records[0].Fields);
            Assert.Equal(["c", "d"], records[1].Fields);
        }
    }

    [Fact]
    public void Last_record_without_a_trailing_newline_is_returned()
    {
        var records = Read("a,b\nc,d");
        Assert.Equal(2, records.Count);
        Assert.Equal(["c", "d"], records[1].Fields);
    }

    [Fact]
    public void Quoted_fields_can_hold_commas_quotes_and_line_breaks()
    {
        var records = Read("\"a,b\",\"say \"\"hi\"\"\",\"line1\nline2\"\nx,y,z\n");
        Assert.Equal(["a,b", "say \"hi\"", "line1\nline2"], records[0].Fields);
        Assert.Null(records[0].Error);
        Assert.Equal(1, records[0].Line);
        Assert.Equal(3, records[1].Line);
    }

    [Fact]
    public void Empty_fields_are_kept()
    {
        Assert.Equal(["a", "", ""], Read("a,,\n")[0].Fields);
    }

    [Theory]
    [InlineData("ab\"cd,x\n")]
    [InlineData("\"ab\"cd,x\n")]
    public void Misplaced_quotes_are_reported(string text)
    {
        Assert.NotNull(Read(text)[0].Error);
    }

    [Fact]
    public void Unterminated_quote_is_reported_on_its_starting_line()
    {
        var records = Read("a,b\nc,\"oops\nmore\n");
        var last = records[^1];
        Assert.Equal(2, last.Line);
        Assert.NotNull(last.Error);
    }

    [Fact]
    public void Empty_text_has_no_records()
    {
        Assert.Empty(Read(""));
    }
}
