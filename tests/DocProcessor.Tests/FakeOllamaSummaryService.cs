using DocProcessor.Shared.DTOs;
using DocProcessor.Shared.Interfaces;

namespace DocProcessor.Tests;

public sealed class FakeOllamaSummaryService : IOllamaSummaryService
{
    public Task<string> GenerateSummaryAsync(IReadOnlyList<DocumentStats> stats, CancellationToken cancellationToken = default)
    {
        int totalFiles = stats.Count;
        int totalWords = stats.Sum(s => s.WordCount);
        return Task.FromResult($"Test summary: Processed {totalFiles} files with {totalWords} total words.");
    }

    public Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult(true);
    }
}
