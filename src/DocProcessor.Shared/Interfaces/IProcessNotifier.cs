namespace DocProcessor.Shared.Interfaces;

public interface IProcessNotifier
{
    Task NotifyStatusChanged(string processId, string status, CancellationToken cancellationToken = default);
    Task NotifyProgressUpdated(string processId, int processedFiles, int totalFiles, int percentage, CancellationToken cancellationToken = default);
    Task NotifyCompleted(string processId, CancellationToken cancellationToken = default);
    Task NotifyFailed(string processId, string error, CancellationToken cancellationToken = default);
}
