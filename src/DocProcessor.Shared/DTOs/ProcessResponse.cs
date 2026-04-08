using System.Text.Json.Serialization;
using DocProcessor.Shared.Enums;

namespace DocProcessor.Shared.DTOs;

public sealed record ProcessResponse
{
    [JsonPropertyName("process_id")]
    public required Guid ProcessId { get; init; }

    [JsonPropertyName("status")]
    [JsonConverter(typeof(JsonStringEnumConverter<ProcessStatus>))]
    public required ProcessStatus Status { get; init; }

    [JsonPropertyName("progress")]
    public ProgressInfo? Progress { get; init; }

    [JsonPropertyName("started_at")]
    public DateTime? StartedAt { get; init; }

    [JsonPropertyName("estimated_completion")]
    public DateTime? EstimatedCompletion { get; init; }

    [JsonPropertyName("results")]
    public ProcessResults? Results { get; init; }

    [JsonPropertyName("error_message")]
    public string? ErrorMessage { get; init; }
}

public sealed record ProgressInfo
{
    [JsonPropertyName("total_files")]
    public int TotalFiles { get; init; }

    [JsonPropertyName("processed_files")]
    public int ProcessedFiles { get; init; }

    [JsonPropertyName("percentage")]
    public int Percentage { get; init; }
}

public sealed record ProcessResults
{
    [JsonPropertyName("total_words")]
    public int TotalWords { get; init; }

    [JsonPropertyName("total_lines")]
    public int TotalLines { get; init; }

    [JsonPropertyName("total_characters")]
    public int TotalCharacters { get; init; }

    [JsonPropertyName("most_frequent_words")]
    public IReadOnlyList<WordFrequency> MostFrequentWords { get; init; } = [];

    [JsonPropertyName("files_processed")]
    public IReadOnlyList<FileProcessedInfo> FilesProcessed { get; init; } = [];

    [JsonPropertyName("summary")]
    public string? Summary { get; init; }
}

public sealed record FileProcessedInfo
{
    [JsonPropertyName("file_name")]
    public required string FileName { get; init; }

    [JsonPropertyName("word_count")]
    public int WordCount { get; init; }

    [JsonPropertyName("line_count")]
    public int LineCount { get; init; }

    [JsonPropertyName("character_count")]
    public int CharacterCount { get; init; }
}
