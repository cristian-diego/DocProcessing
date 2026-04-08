using Microsoft.AspNetCore.SignalR;

namespace DocProcessor.Api.Hubs;

/// <summary>
/// SignalR hub for real-time process status updates.
/// </summary>
public sealed class ProcessHub : Hub
{
    private readonly ILogger<ProcessHub> _logger;

    public ProcessHub(ILogger<ProcessHub> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Subscribe to updates for a specific process.
    /// </summary>
    public async Task SubscribeToProcess(string processId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, processId).ConfigureAwait(false);
        _logger.LogInformation("Client {ConnectionId} subscribed to process {ProcessId}",
            Context.ConnectionId, processId);
    }

    /// <summary>
    /// Unsubscribe from updates for a specific process.
    /// </summary>
    public async Task UnsubscribeFromProcess(string processId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, processId).ConfigureAwait(false);
        _logger.LogInformation("Client {ConnectionId} unsubscribed from process {ProcessId}",
            Context.ConnectionId, processId);
    }

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        _logger.LogInformation("Client {ConnectionId} disconnected", Context.ConnectionId);
        return base.OnDisconnectedAsync(exception);
    }
}
