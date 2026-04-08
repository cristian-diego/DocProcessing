using System.Text.Json.Serialization;

namespace DocProcessor.Shared.DTOs;

public sealed record StartProcessRequest
{
    [JsonPropertyName("folder_path")]
    public string? FolderPath { get; init; }

    [JsonPropertyName("batch_size")]
    public int? BatchSize { get; init; }
}
