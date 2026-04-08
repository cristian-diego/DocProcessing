namespace DocProcessor.Api.Data;

public sealed class ActivityLogEntity
{
    public Guid Id { get; set; }
    public Guid ProcessId { get; set; }
    public DateTime Timestamp { get; set; }
    public string Level { get; set; } = "Info";
    public string Message { get; set; } = string.Empty;

    public ProcessEntity Process { get; set; } = null!;
}
