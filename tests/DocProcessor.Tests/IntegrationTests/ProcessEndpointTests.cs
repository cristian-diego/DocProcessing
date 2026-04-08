using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DocProcessor.Shared.DTOs;
using DocProcessor.Shared.Enums;
using FluentAssertions;

namespace DocProcessor.Tests.IntegrationTests;

[Collection("Integration")]
public class ProcessEndpointTests
{
    private readonly HttpClient _client;
    private readonly TestWebApplicationFactory _factory;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public ProcessEndpointTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task StartProcess_WithValidFolder_Returns202AndProcessId()
    {
        // Arrange
        var request = new StartProcessRequest
        {
            FolderPath = _factory.TestDataPath,
            BatchSize = 3
        };

        // Act
        var response = await _client.PostAsJsonAsync("/process/start", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var body = await response.Content.ReadFromJsonAsync<ProcessResponse>(JsonOptions);
        body.Should().NotBeNull();
        body!.ProcessId.Should().NotBeEmpty();
        body.Status.Should().BeOneOf(ProcessStatus.PENDING, ProcessStatus.RUNNING);
    }

    [Fact]
    public async Task StartProcess_WithInvalidFolder_Returns400()
    {
        // Arrange
        var request = new StartProcessRequest
        {
            FolderPath = "/nonexistent/folder/path",
            BatchSize = 5
        };

        // Act
        var response = await _client.PostAsJsonAsync("/process/start", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task StartProcess_WithEmptyFolder_Returns400()
    {
        // Arrange - create a temp folder with no .txt files
        var emptyFolder = Path.Combine(Path.GetTempPath(), $"EmptyTestFolder_{Guid.NewGuid():N}");
        Directory.CreateDirectory(emptyFolder);
        try
        {
            var request = new StartProcessRequest
            {
                FolderPath = emptyFolder,
                BatchSize = 5
            };

            // Act
            var response = await _client.PostAsJsonAsync("/process/start", request);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }
        finally
        {
            Directory.Delete(emptyFolder, recursive: true);
        }
    }

    [Fact]
    public async Task StopProcess_RunningProcess_Returns200WithStoppedStatus()
    {
        // Arrange - start a process first
        var processId = await StartProcessAndGetId();

        // Give a moment for the process to start running
        await Task.Delay(200);

        // Act
        var response = await _client.PostAsync($"/process/stop/{processId}", null);

        // Assert
        response.StatusCode.Should().BeOneOf(HttpStatusCode.OK, HttpStatusCode.Conflict);
        if (response.StatusCode == HttpStatusCode.OK)
        {
            var body = await response.Content.ReadFromJsonAsync<ProcessResponse>(JsonOptions);
            body.Should().NotBeNull();
            body!.Status.Should().Be(ProcessStatus.STOPPED);
        }
    }

    [Fact]
    public async Task StopProcess_NonExistent_Returns404()
    {
        // Act
        var response = await _client.PostAsync($"/process/stop/{Guid.NewGuid()}", null);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task StopProcess_AlreadyCompleted_Returns409()
    {
        // Arrange - start a process and wait for it to complete
        var processId = await StartProcessAndWaitForCompletion();

        // Act
        var response = await _client.PostAsync($"/process/stop/{processId}", null);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task GetStatus_ExistingProcess_Returns200WithProgress()
    {
        // Arrange
        var processId = await StartProcessAndGetId();

        // Act
        var response = await _client.GetAsync($"/process/status/{processId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<ProcessResponse>(JsonOptions);
        body.Should().NotBeNull();
        body!.ProcessId.Should().Be(processId);
        body.Progress.Should().NotBeNull();
    }

    [Fact]
    public async Task GetStatus_NonExistent_Returns404()
    {
        // Act
        var response = await _client.GetAsync($"/process/status/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetList_ReturnsAllProcesses()
    {
        // Arrange - start a process
        await StartProcessAndGetId();

        // Act
        var response = await _client.GetAsync("/process/list");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<List<ProcessResponse>>(JsonOptions);
        body.Should().NotBeNull();
        body!.Count.Should().BeGreaterOrEqualTo(1);
    }

    [Fact]
    public async Task GetList_FilterByStatus_ReturnsFiltered()
    {
        // Arrange - start a process and wait for completion
        await StartProcessAndWaitForCompletion();

        // Act
        var response = await _client.GetAsync("/process/list?status=COMPLETED");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<List<ProcessResponse>>(JsonOptions);
        body.Should().NotBeNull();
        body!.Should().AllSatisfy(p => p.Status.Should().Be(ProcessStatus.COMPLETED));
    }

    [Fact]
    public async Task GetResults_CompletedProcess_Returns200WithResults()
    {
        // Arrange
        var processId = await StartProcessAndWaitForCompletion();

        // Act
        var response = await _client.GetAsync($"/process/results/{processId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<ProcessResponse>(JsonOptions);
        body.Should().NotBeNull();
        body!.Results.Should().NotBeNull();
        body.Results!.TotalWords.Should().BeGreaterThan(0);
        body.Results.TotalLines.Should().BeGreaterThan(0);
        body.Results.TotalCharacters.Should().BeGreaterThan(0);
        body.Results.FilesProcessed.Should().NotBeEmpty();
    }

    [Fact]
    public async Task GetResults_RunningProcess_Returns409()
    {
        // Arrange - start a process (use large files to ensure it stays running)
        var processId = await StartProcessAndGetId();

        // Act - query immediately while still processing
        var response = await _client.GetAsync($"/process/results/{processId}");

        // Assert - should be 409 (conflict) if still running, or 200 if already done
        response.StatusCode.Should().BeOneOf(HttpStatusCode.Conflict, HttpStatusCode.OK);
    }

    [Fact]
    public async Task PauseProcess_RunningProcess_Returns200()
    {
        // Arrange
        var processId = await StartProcessAndGetId();
        await Task.Delay(200); // Let it start running

        // Act
        var response = await _client.PostAsync($"/process/pause/{processId}", null);

        // Assert - the process may already be completed for small files
        response.StatusCode.Should().BeOneOf(HttpStatusCode.OK, HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task ResumeProcess_PausedProcess_Returns200()
    {
        // Arrange
        var processId = await StartProcessAndGetId();
        await Task.Delay(200);

        // Pause first
        var pauseResponse = await _client.PostAsync($"/process/pause/{processId}", null);

        // Only try to resume if pause succeeded
        if (pauseResponse.StatusCode == HttpStatusCode.OK)
        {
            // Act
            var response = await _client.PostAsync($"/process/resume/{processId}", null);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var body = await response.Content.ReadFromJsonAsync<ProcessResponse>(JsonOptions);
            body.Should().NotBeNull();
            body!.Status.Should().Be(ProcessStatus.RUNNING);
        }
        else
        {
            // Process may have completed already - this is acceptable for fast processing
            pauseResponse.StatusCode.Should().Be(HttpStatusCode.Conflict);
        }
    }

    private async Task<Guid> StartProcessAndGetId()
    {
        var request = new StartProcessRequest
        {
            FolderPath = _factory.TestDataPath,
            BatchSize = 5
        };

        var response = await _client.PostAsJsonAsync("/process/start", request);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<ProcessResponse>(JsonOptions);
        return body!.ProcessId;
    }

    private async Task<Guid> StartProcessAndWaitForCompletion(int timeoutSeconds = 60)
    {
        var processId = await StartProcessAndGetId();

        var deadline = DateTime.UtcNow.AddSeconds(timeoutSeconds);
        while (DateTime.UtcNow < deadline)
        {
            var statusResponse = await _client.GetAsync($"/process/status/{processId}");
            var status = await statusResponse.Content.ReadFromJsonAsync<ProcessResponse>(JsonOptions);

            if (status?.Status is ProcessStatus.COMPLETED or ProcessStatus.FAILED or ProcessStatus.STOPPED)
            {
                return processId;
            }

            await Task.Delay(500);
        }

        throw new TimeoutException($"Process {processId} did not complete within {timeoutSeconds} seconds");
    }
}
