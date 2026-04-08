using DocProcessor.Shared.DTOs;

namespace DocProcessor.Shared.Interfaces;

public interface IProcessingEngine
{
    Task<IReadOnlyList<DocumentStats>> ProcessBatchAsync(
        IReadOnlyList<FileInfo> files,
        int batchSize,
        Guid processId,
        IProgress<(int processed, int total)> progress,
        CancellationToken cancellationToken = default);
}
