using DocProcessor.Shared.Enums;

namespace DocProcessor.Api.Data;

public sealed class ProcessEntity
{
    public Guid Id { get; set; }
    public ProcessStatus Status { get; set; }
    public string FolderPath { get; set; } = string.Empty;
    public int BatchSize { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? ErrorMessage { get; set; }
    public int TotalFiles { get; set; }
    public int ProcessedFiles { get; set; }

    public ProcessResultEntity? Result { get; set; }
    public ICollection<ActivityLogEntity> ActivityLogs { get; set; } = [];
}
