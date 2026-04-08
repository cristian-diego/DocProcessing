namespace DocProcessor.Api.Options;

public sealed class ProcessingOptions
{
    public const string SectionName = "ProcessingOptions";

    public string DefaultFolder { get; set; } = "testdata";
    public int DefaultBatchSize { get; set; } = 5;
    public int MaxConcurrentProcesses { get; set; } = 5;
}
