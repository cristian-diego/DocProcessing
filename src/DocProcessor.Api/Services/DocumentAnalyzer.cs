using DocProcessor.Shared.DTOs;
using DocProcessor.Shared.Interfaces;

namespace DocProcessor.Api.Services;

public sealed class DocumentAnalyzer : IDocumentAnalyzer
{
    private static readonly HashSet<string> StopWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "the", "a", "an", "is", "are", "was", "were", "to", "of", "in",
        "for", "on", "with", "at", "by", "from", "it", "this", "that",
        "and", "or", "but", "not", "be", "have", "has", "had", "do",
        "does", "did", "will", "would", "could", "should", "can", "may", "might"
    };

    public async Task<DocumentStats> AnalyzeAsync(string filePath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        var fileInfo = new FileInfo(filePath);
        if (!fileInfo.Exists)
        {
            throw new FileNotFoundException("File not found.", filePath);
        }

        int lineCount = 0;
        int wordCount = 0;
        int charCount = 0;
        var wordFrequencies = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        using var reader = new StreamReader(filePath);
        string? line;
        while ((line = await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false)) is not null)
        {
            cancellationToken.ThrowIfCancellationRequested();

            lineCount++;
            charCount += line.Length;

            foreach (string word in ExtractWords(line))
            {
                wordCount++;
                if (!StopWords.Contains(word))
                {
                    wordFrequencies[word] = wordFrequencies.TryGetValue(word, out int count) ? count + 1 : 1;
                }
            }
        }

        IReadOnlyList<WordFrequency> mostFrequent = wordFrequencies
            .OrderByDescending(static kv => kv.Value)
            .ThenBy(static kv => kv.Key, StringComparer.OrdinalIgnoreCase)
            .Take(10)
            .Select(static kv => new WordFrequency(kv.Key, kv.Value))
            .ToArray();

        return new DocumentStats(
            FileName: fileInfo.Name,
            FilePath: fileInfo.FullName,
            FileSizeBytes: fileInfo.Length,
            WordCount: wordCount,
            LineCount: lineCount,
            CharacterCount: charCount,
            MostFrequentWords: mostFrequent);
    }

    private static IEnumerable<string> ExtractWords(string line)
    {
        int start = -1;
        for (int i = 0; i <= line.Length; i++)
        {
            bool isLetterOrDigit = i < line.Length && char.IsLetterOrDigit(line[i]);
            if (isLetterOrDigit && start < 0)
            {
                start = i;
            }
            else if (!isLetterOrDigit && start >= 0)
            {
                yield return line[start..i];
                start = -1;
            }
        }
    }
}
