using System.Text.Json.Serialization;

namespace DocProcessor.Shared.DTOs;

public sealed record FileUploadResult
{
    [JsonPropertyName("file_name")]
    public required string FileName { get; init; }

    [JsonPropertyName("file_size")]
    public long FileSize { get; init; }

    [JsonPropertyName("saved_path")]
    public required string SavedPath { get; init; }

    [JsonPropertyName("success")]
    public bool Success { get; init; }

    [JsonPropertyName("error")]
    public string? Error { get; init; }
}
