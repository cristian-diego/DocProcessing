using DocProcessor.Shared.Enums;
using Microsoft.AspNetCore.SignalR.Client;

namespace DocProcessor.Web.Services;

public sealed class ProcessHubClient : IAsyncDisposable
{
    private readonly HubConnection _connection;
    private bool _disposed;

    public event Action<Guid, string>? OnProcessStatusChanged;
    public event Action<Guid, int>? OnProcessProgressUpdated;
    public event Action<Guid, ProcessStatus>? OnStatusChanged;
    public event Action<Guid, int, int, int>? OnProgressUpdated;
    public event Action<Guid>? OnProcessCompleted;
    public event Action<Guid, string>? OnProcessFailed;

    public bool IsConnected => _connection.State == HubConnectionState.Connected;

    public ProcessHubClient(IConfiguration configuration)
    {
        var apiBaseUrl = configuration["ApiBaseUrl"] ?? "http://localhost:5000";

        _connection = new HubConnectionBuilder()
            .WithUrl($"{apiBaseUrl}/hubs/process")
            .WithAutomaticReconnect()
            .Build();

        _connection.On<Guid, string>("ProcessStatusChanged", (processId, status) =>
        {
            OnProcessStatusChanged?.Invoke(processId, status);

            if (Enum.TryParse<ProcessStatus>(status, out var parsedStatus))
            {
                OnStatusChanged?.Invoke(processId, parsedStatus);

                if (parsedStatus == ProcessStatus.COMPLETED)
                {
                    OnProcessCompleted?.Invoke(processId);
                }
            }
        });

        _connection.On<Guid, int>("ProcessProgressUpdated", (processId, percentage) =>
        {
            OnProcessProgressUpdated?.Invoke(processId, percentage);
            OnProgressUpdated?.Invoke(processId, 0, 0, percentage);
        });

        _connection.On<Guid, string>("ProcessFailed", (processId, error) =>
        {
            OnProcessFailed?.Invoke(processId, error);
        });
    }

    public async Task StartAsync()
    {
        if (_connection.State == HubConnectionState.Disconnected)
        {
            await _connection.StartAsync();
        }
    }

    public async Task StopAsync()
    {
        if (_connection.State != HubConnectionState.Disconnected)
        {
            await _connection.StopAsync();
        }
    }

    public Task SubscribeToProcessAsync(Guid processId)
    {
        if (_connection.State == HubConnectionState.Connected)
        {
            return _connection.InvokeAsync("SubscribeToProcess", processId);
        }
        return Task.CompletedTask;
    }

    public Task UnsubscribeFromProcessAsync(Guid processId)
    {
        if (_connection.State == HubConnectionState.Connected)
        {
            return _connection.InvokeAsync("UnsubscribeFromProcess", processId);
        }
        return Task.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        await _connection.DisposeAsync();
    }
}
