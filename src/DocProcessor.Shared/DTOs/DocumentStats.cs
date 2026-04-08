namespace DocProcessor.Shared.DTOs;

public sealed record DocumentStats(
    string FileName,
    string FilePath,
    long FileSizeBytes,
    int WordCount,
    int LineCount,
    int CharacterCount,
    IReadOnlyList<WordFrequency> MostFrequentWords);

public sealed record WordFrequency(string Word, int Count);
