using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DocProcessor.Shared.DTOs;
using DocProcessor.Shared.Enums;
using FluentAssertions;

namespace DocProcessor.Tests.IntegrationTests;

[Collection("Integration")]
public class ConcurrencyTests
{
    private readonly HttpClient _client;
    private readonly TestWebApplicationFactory _factory;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public ConcurrencyTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task MultipleConcurrentProcesses_AllComplete()
    {
        // Arrange - start multiple processes concurrently
        var startTasks = Enumerable.Range(0, 3).Select(_ => StartProcessAndGetId());
        var processIds = await Task.WhenAll(startTasks);

        // Act - wait for all to complete
        var completionTasks = processIds.Select(id => WaitForCompletion(id, timeoutSeconds: 120));
        var results = await Task.WhenAll(completionTasks);

        // Assert
        results.Should().AllSatisfy(r =>
        {
            r.Should().NotBeNull();
            r!.Status.Should().Be(ProcessStatus.COMPLETED);
            r.Results.Should().NotBeNull();
            r.Results!.TotalWords.Should().BeGreaterThan(0);
        });
    }

    [Fact]
    public async Task StopOneProcess_OthersUnaffected()
    {
        // Arrange - start two processes
        var processId1 = await StartProcessAndGetId();
        var processId2 = await StartProcessAndGetId();

        await Task.Delay(200); // Give them a moment to start

        // Act - stop the first process
        await _client.PostAsync($"/process/stop/{processId1}", null);

        // Wait for the second process to complete
        var result2 = await WaitForCompletion(processId2, timeoutSeconds: 120);

        // Assert
        var status1Response = await _client.GetAsync($"/process/status/{processId1}");
        var status1 = await status1Response.Content.ReadFromJsonAsync<ProcessResponse>(JsonOptions);

        status1.Should().NotBeNull();
        status1!.Status.Should().BeOneOf(ProcessStatus.STOPPED, ProcessStatus.COMPLETED);

        result2.Should().NotBeNull();
        result2!.Status.Should().Be(ProcessStatus.COMPLETED);
    }

    [Fact]
    public async Task ConcurrentStateTransitions_NoRaceConditions()
    {
        // Arrange - start a process
        var processId = await StartProcessAndGetId();
        await Task.Delay(200);

        // Act - send concurrent stop requests for the same process
        var stopTasks = Enumerable.Range(0, 5).Select(_ =>
            _client.PostAsync($"/process/stop/{processId}", null));
        var responses = await Task.WhenAll(stopTasks);

        // Assert - at least one should succeed (200), the rest may be 409 (conflict) or 200
        var statusCodes = responses.Select(r => r.StatusCode).ToList();
        statusCodes.Should().Contain(code =>
            code == HttpStatusCode.OK || code == HttpStatusCode.Conflict,
            "concurrent stop requests should not cause server errors");

        // No 500 errors should occur
        statusCodes.Should().NotContain(HttpStatusCode.InternalServerError);

        // Final state should be consistent
        var finalResponse = await _client.GetAsync($"/process/status/{processId}");
        var finalStatus = await finalResponse.Content.ReadFromJsonAsync<ProcessResponse>(JsonOptions);
        finalStatus.Should().NotBeNull();
        finalStatus!.Status.Should().BeOneOf(
            ProcessStatus.STOPPED,
            ProcessStatus.COMPLETED,
            ProcessStatus.FAILED);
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

    private async Task<ProcessResponse?> WaitForCompletion(Guid processId, int timeoutSeconds = 60)
    {
        var deadline = DateTime.UtcNow.AddSeconds(timeoutSeconds);
        while (DateTime.UtcNow < deadline)
        {
            var statusResponse = await _client.GetAsync($"/process/status/{processId}");
            var status = await statusResponse.Content.ReadFromJsonAsync<ProcessResponse>(JsonOptions);

            if (status?.Status is ProcessStatus.COMPLETED or ProcessStatus.FAILED or ProcessStatus.STOPPED)
            {
                return status;
            }

            await Task.Delay(500);
        }

        throw new TimeoutException($"Process {processId} did not complete within {timeoutSeconds} seconds");
    }
}
