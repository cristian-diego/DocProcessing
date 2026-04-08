namespace DocProcessor.Api.Options;

public sealed class OllamaOptions
{
    public const string SectionName = "OllamaOptions";

    public string Endpoint { get; set; } = "http://localhost:11434";
    public string Model { get; set; } = "llama3.2";
    public int TimeoutSeconds { get; set; } = 60;
}
