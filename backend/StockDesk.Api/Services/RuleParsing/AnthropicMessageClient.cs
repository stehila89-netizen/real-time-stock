using System.Text.Json;
using Anthropic;
using Anthropic.Models.Messages;
using Microsoft.Extensions.Options;
using StockDesk.Api.Options;

namespace StockDesk.Api.Services.RuleParsing;

/// <summary>The only class that talks to the Anthropic API. Answers are forced into the catalog's JSON schema.</summary>
public sealed class AnthropicMessageClient(IOptions<AnthropicOptions> options) : IClaudeMessageClient
{
    public async Task<string?> CompleteJsonAsync(ClaudeRequest request, CancellationToken ct)
    {
        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.ApiKey))
            throw new ClaudeUnavailableException("not_configured");

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(Math.Max(1, settings.TimeoutSeconds)));

        try
        {
            AnthropicClient client = new() { ApiKey = settings.ApiKey };
            var response = await client.Messages.Create(new MessageCreateParams
            {
                Model = request.Model,
                MaxTokens = request.MaxTokens,
                System = request.System,
                Messages = [new UserMessageParam { Content = request.User }],
                OutputConfig = new OutputConfig
                {
                    Format = new JsonOutputFormat { Schema = RuleCatalog.BuildSchema() },
                },
            }, timeout.Token);

            var text = string.Concat(response.Content.Select(b => b.Value).OfType<TextBlock>().Select(t => t.Text));
            return string.IsNullOrWhiteSpace(text) ? null : text;
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new ClaudeUnavailableException("timeout");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Only the exception type goes forward: its message could contain request details.
            throw new ClaudeUnavailableException(ex.GetType().Name);
        }
    }
}
