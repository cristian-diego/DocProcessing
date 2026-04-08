using DocProcessor.Api.Hubs;
using DocProcessor.Shared.Interfaces;
using Microsoft.AspNetCore.SignalR;

namespace DocProcessor.Api.Services;

public sealed class SignalRProcessNotifier(
    IHubContext<ProcessHub> hubContext,
    ILogger<SignalRProcessNotifier> logger) : IProcessNotifier
{
    public async Task NotifyStatusChanged(string processId, string status, CancellationToken cancellationToken = default)
    {
        logger.LogDebug("Notifying status changed for process {ProcessId}: {Status}", processId, status);
        await hubContext.Clients.Group(processId)
            .SendAsync("ProcessStatusChanged", processId, status, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task NotifyProgressUpdated(string processId, int processedFiles, int totalFiles, int percentage, CancellationToken cancellationToken = default)
    {
        logger.LogDebug("Notifying progress for process {ProcessId}: {Processed}/{Total} ({Percentage}%)",
            processId, processedFiles, totalFiles, percentage);
        await hubContext.Clients.Group(processId)
            .SendAsync("ProcessProgressUpdated", processId, processedFiles, totalFiles, percentage, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task NotifyCompleted(string processId, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Notifying completion for process {ProcessId}", processId);
        await hubContext.Clients.Group(processId)
            .SendAsync("ProcessCompleted", processId, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task NotifyFailed(string processId, string error, CancellationToken cancellationToken = default)
    {
        logger.LogWarning("Notifying failure for process {ProcessId}: {Error}", processId, error);
        await hubContext.Clients.Group(processId)
            .SendAsync("ProcessFailed", processId, error, cancellationToken)
            .ConfigureAwait(false);
    }
}
