namespace StockDesk.Api.Options;

public class AnthropicOptions
{
    public const string Section = "Anthropic";

    /// <summary>Set with `dotnet user-secrets set "Anthropic:ApiKey" "&lt;key&gt;"`. Never in a file.</summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>Model id. Comes from configuration only, never a literal in code.</summary>
    public string Model { get; set; } = string.Empty;

    public int TimeoutSeconds { get; set; } = 20;

    /// <summary>Room for the short JSON answer and for the model's own thinking.</summary>
    public int MaxTokens { get; set; } = 4000;
}
