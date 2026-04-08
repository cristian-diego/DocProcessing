using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DocProcessor.Api.Options;
using DocProcessor.Shared.DTOs;
using DocProcessor.Shared.Interfaces;
using Microsoft.Extensions.Options;

namespace DocProcessor.Api.Services;

public sealed class OllamaSummaryService(
    HttpClient httpClient,
    IOptions<OllamaOptions> options,
    ILogger<OllamaSummaryService> logger) : IOllamaSummaryService
{
    private readonly OllamaOptions _options = options.Value;

    public async Task<string> GenerateSummaryAsync(IReadOnlyList<DocumentStats> stats, CancellationToken cancellationToken = default)
    {
        if (stats.Count == 0)
        {
            return "No documents to summarize.";
        }

        var contentBuilder = new System.Text.StringBuilder();
        contentBuilder.AppendLine($"Document Processing Results ({stats.Count} files):");

        foreach (var stat in stats)
        {
            contentBuilder.AppendLine($"- {stat.FileName}: {stat.WordCount} words, {stat.LineCount} lines, {stat.CharacterCount} characters");
            if (stat.MostFrequentWords.Count > 0)
            {
                var topWords = string.Join(", ", stat.MostFrequentWords.Take(5).Select(w => $"{w.Word}({w.Count})"));
                contentBuilder.AppendLine($"  Top words: {topWords}");
            }
        }

        var prompt = $"Summarize the following document processing results concisely:\n{contentBuilder}";

        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(TimeSpan.FromSeconds(_options.TimeoutSeconds));

            var request = new OllamaGenerateRequest
            {
                Model = _options.Model,
                Prompt = prompt,
                Stream = false
            };

            var response = await httpClient.PostAsJsonAsync(
                "/api/generate",
                request,
                OllamaJsonContext.Default.OllamaGenerateRequest,
                cts.Token).ConfigureAwait(false);

            response.EnsureSuccessStatusCode();

            var result = await response.Content.ReadFromJsonAsync(
                OllamaJsonContext.Default.OllamaGenerateResponse,
                cts.Token).ConfigureAwait(false);

            return result?.Response ?? "Summary unavailable - empty response from Ollama.";
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("Ollama request timed out after {Timeout} seconds", _options.TimeoutSeconds);
            return "Summary unavailable - Ollama request timed out.";
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "Failed to connect to Ollama at {Endpoint}", _options.Endpoint);
            return "Summary unavailable - Ollama service not reachable.";
        }
#pragma warning disable CA1031 // Catch more specific exception type - graceful fallback required
        catch (Exception ex)
#pragma warning restore CA1031
        {
            logger.LogWarning(ex, "Unexpected error calling Ollama");
            return "Summary unavailable - Ollama service not reachable.";
        }
    }

    public async Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(TimeSpan.FromSeconds(5));

            var response = await httpClient.GetAsync("/api/tags", cts.Token).ConfigureAwait(false);
            return response.IsSuccessStatusCode;
        }
#pragma warning disable CA1031 // Catch more specific exception type - availability check
        catch
#pragma warning restore CA1031
        {
            return false;
        }
    }
}

internal sealed record OllamaGenerateRequest
{
    [JsonPropertyName("model")]
    public required string Model { get; init; }

    [JsonPropertyName("prompt")]
    public required string Prompt { get; init; }

    [JsonPropertyName("stream")]
    public bool Stream { get; init; }
}

internal sealed record OllamaGenerateResponse
{
    [JsonPropertyName("response")]
    public string? Response { get; init; }
}

[JsonSerializable(typeof(OllamaGenerateRequest))]
[JsonSerializable(typeof(OllamaGenerateResponse))]
internal sealed partial class OllamaJsonContext : JsonSerializerContext;
