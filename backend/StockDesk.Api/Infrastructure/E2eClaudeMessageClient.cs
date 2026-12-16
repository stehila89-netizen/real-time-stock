using System.Text.Json;
using StockDesk.Api.Services.RuleParsing;

namespace StockDesk.Api.Infrastructure;

/// <summary>
/// Used only in the "E2E" environment, so browser tests never call the network. It reads the keyword in the
/// user's sentence and returns a fixed answer in the same shape Claude is forced to return.
/// </summary>
public sealed class E2eClaudeMessageClient : IClaudeMessageClient
{
    public Task<string?> CompleteJsonAsync(ClaudeRequest request, CancellationToken ct)
    {
        // Only the user's sentence counts, not the list of portfolio groups that travels with it.
        var start = request.User.IndexOf("<request>", StringComparison.Ordinal) + "<request>".Length;
        var end = request.User.IndexOf("</request>", StringComparison.Ordinal);
        var sentence = end > start ? request.User[start..end] : string.Empty;
        if (sentence.Contains("תקלה"))
            throw new ClaudeUnavailableException("e2e_failure");

        var answer = sentence switch
        {
            _ when sentence.Contains("נבידיה") => Rule("DailyChange", "NVDA", threshold: 5),
            _ when sentence.Contains("טבע") => Rule("DailyChange", "TEVA", threshold: 5),
            _ when sentence.Contains("טכנולוגיה") => Rule("MaxGroup", "", "Sector", "טכנולוגיה", 15),
            _ when sentence.Contains("שקניתי") => Rule("Drawdown", "", threshold: 20),
            _ => """{"outcome":"cannot_map","type":"none","symbol":"","group_kind":"none","group_value":"","threshold":0}""",
        };
        return Task.FromResult<string?>(answer);
    }

    private static string Rule(string type, string symbol, string groupKind = "none", string groupValue = "", decimal threshold = 10) =>
        JsonSerializer.Serialize(new Dictionary<string, object>
        {
            ["outcome"] = "rule", ["type"] = type, ["symbol"] = symbol,
            ["group_kind"] = groupKind, ["group_value"] = groupValue, ["threshold"] = threshold,
        });
}
