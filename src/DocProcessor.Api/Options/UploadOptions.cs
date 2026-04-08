namespace DocProcessor.Api.Options;

public sealed class UploadOptions
{
    public const string SectionName = "UploadOptions";

    public string UploadPath { get; set; } = "uploads";
    public int MaxFileSizeMb { get; set; } = 10;
}
