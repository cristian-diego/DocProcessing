using DocProcessor.Api.Data;
using DocProcessor.Api.Services;
using DocProcessor.Shared.Enums;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DocProcessor.Tests.UnitTests;

public class ProcessManagerTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly ServiceProvider _serviceProvider;
    private readonly ProcessManager _processManager;

    public ProcessManagerTests()
    {
        // Keep a single connection open so the in-memory DB persists across scopes
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        var services = new ServiceCollection();

        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlite(_connection));

        _serviceProvider = services.BuildServiceProvider();

        // Initialize the database schema
        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Database.EnsureCreated();

        _processManager = new ProcessManager(_serviceProvider.GetRequiredService<IServiceScopeFactory>());
    }

    public void Dispose()
    {
        _processManager.Dispose();
        _serviceProvider.Dispose();
        _connection.Dispose();
    }

    [Fact]
    public async Task CreateProcess_ReturnsNewProcessInPendingState()
    {
        // Act
        var processId = await _processManager.CreateProcessAsync("/test/folder", batchSize: 5);

        // Assert
        processId.Should().NotBeEmpty();

        var process = await _processManager.GetProcessAsync(processId);
        process.Should().NotBeNull();
        process!.Status.Should().Be(ProcessStatus.PENDING);
        process.ProcessId.Should().Be(processId);
    }

    [Fact]
    public async Task TransitionState_ValidTransition_Succeeds()
    {
        // Arrange
        var processId = await _processManager.CreateProcessAsync("/test/folder", batchSize: 5);

        // Act - PENDING -> RUNNING
        var result = await _processManager.UpdateStatusAsync(processId, ProcessStatus.RUNNING);

        // Assert
        result.Should().BeTrue();

        var process = await _processManager.GetProcessAsync(processId);
        process!.Status.Should().Be(ProcessStatus.RUNNING);
    }

    [Fact]
    public async Task TransitionState_InvalidTransition_ReturnsFalse()
    {
        // Arrange
        var processId = await _processManager.CreateProcessAsync("/test/folder", batchSize: 5);

        // Act - PENDING -> COMPLETED is not a valid transition
        var result = await _processManager.UpdateStatusAsync(processId, ProcessStatus.COMPLETED);

        // Assert
        result.Should().BeFalse();

        var process = await _processManager.GetProcessAsync(processId);
        process!.Status.Should().Be(ProcessStatus.PENDING);
    }

    [Fact]
    public async Task StopProcess_CancelsCancellationToken()
    {
        // Arrange
        var processId = await _processManager.CreateProcessAsync("/test/folder", batchSize: 5);
        var cts = _processManager.GetOrCreateCancellationToken(processId);

        // Move to RUNNING state first
        await _processManager.UpdateStatusAsync(processId, ProcessStatus.RUNNING);

        // Act
        var cancelled = _processManager.TryCancelProcess(processId);

        // Assert
        cancelled.Should().BeTrue();
        cts.IsCancellationRequested.Should().BeTrue();
    }
}
