using DocProcessor.Shared.DTOs;

namespace DocProcessor.Shared.Interfaces;

public interface IOllamaSummaryService
{
    Task<string> GenerateSummaryAsync(IReadOnlyList<DocumentStats> stats, CancellationToken cancellationToken = default);
    Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default);
}
