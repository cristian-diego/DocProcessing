namespace DocProcessor.Api.Data;

public sealed class ProcessResultEntity
{
    public Guid Id { get; set; }
    public Guid ProcessId { get; set; }
    public int TotalWords { get; set; }
    public int TotalLines { get; set; }
    public int TotalCharacters { get; set; }
    public string MostFrequentWordsJson { get; set; } = "[]";
    public string FilesProcessedJson { get; set; } = "[]";
    public string? Summary { get; set; }

    public ProcessEntity Process { get; set; } = null!;
}
