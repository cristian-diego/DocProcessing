using DocProcessor.Shared.DTOs;
using DocProcessor.Shared.Enums;

namespace DocProcessor.Shared.Interfaces;

public interface IProcessManager
{
    Task<Guid> CreateProcessAsync(string folderPath, int batchSize, CancellationToken cancellationToken = default);
    Task<ProcessResponse?> GetProcessAsync(Guid processId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ProcessResponse>> GetAllProcessesAsync(CancellationToken cancellationToken = default);
    Task<bool> UpdateStatusAsync(Guid processId, ProcessStatus status, CancellationToken cancellationToken = default);
    Task UpdateProgressAsync(Guid processId, int processedFiles, int totalFiles, CancellationToken cancellationToken = default);
    Task SaveResultsAsync(Guid processId, IReadOnlyList<DocumentStats> results, CancellationToken cancellationToken = default);
    Task SetErrorAsync(Guid processId, string errorMessage, CancellationToken cancellationToken = default);
    CancellationTokenSource GetOrCreateCancellationToken(Guid processId);
    bool TryCancelProcess(Guid processId);
}
