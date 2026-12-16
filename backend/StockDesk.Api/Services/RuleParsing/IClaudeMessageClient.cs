namespace StockDesk.Api.Services.RuleParsing;

/// <summary>Everything that leaves the machine in one call: nothing else is sent.</summary>
public record ClaudeRequest(string Model, string System, string User, int MaxTokens);

/// <summary>Claude could not be reached or is not set up. The message is safe to log (no content, no key).</summary>
public class ClaudeUnavailableException(string reason, Exception? inner = null) : Exception(reason, inner);

/// <summary>Thin wrapper over the Anthropic SDK, so tests can replace the network with a fake.</summary>
public interface IClaudeMessageClient
{
    /// <summary>Returns the JSON text of the answer, or null when the model returned no text (for example a refusal).</summary>
    Task<string?> CompleteJsonAsync(ClaudeRequest request, CancellationToken ct);
}
