using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DocProcessor.Shared.DTOs;
using DocProcessor.Shared.Enums;
using FluentAssertions;

namespace DocProcessor.Tests.IntegrationTests;

[Collection("Integration")]
public class LargeFileTests
{
    private readonly HttpClient _client;
    private readonly TestWebApplicationFactory _factory;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public LargeFileTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task ProcessLargeFile_1MB_CompletesSuccessfully()
    {
        // Arrange - create a folder with just the large encyclopedia file
        var tempFolder = CreateTempFolderWithLargeFile("large_encyclopedia.txt");
        try
        {
            var processId = await StartProcessForFolder(tempFolder);

            // Act - wait for completion
            var result = await WaitForCompletion(processId, timeoutSeconds: 60);

            // Assert
            result.Should().NotBeNull();
            result!.Status.Should().Be(ProcessStatus.COMPLETED);
        }
        finally
        {
            Directory.Delete(tempFolder, recursive: true);
        }
    }

    [Fact]
    public async Task ProcessLargeFile_ResultsAreAccurate()
    {
        // Arrange
        var tempFolder = CreateTempFolderWithLargeFile("large_encyclopedia.txt");
        try
        {
            var processId = await StartProcessForFolder(tempFolder);
            var result = await WaitForCompletion(processId, timeoutSeconds: 60);

            // Act
            var resultsResponse = await _client.GetAsync($"/process/results/{processId}");
            var body = await resultsResponse.Content.ReadFromJsonAsync<ProcessResponse>(JsonOptions);

            // Assert
            body.Should().NotBeNull();
            body!.Results.Should().NotBeNull();
            body.Results!.TotalWords.Should().BeGreaterThan(1000);
            body.Results.TotalLines.Should().BeGreaterThan(10);
            body.Results.TotalCharacters.Should().BeGreaterThan(100000);
            body.Results.MostFrequentWords.Should().NotBeEmpty();
            body.Results.FilesProcessed.Should().HaveCount(1);
        }
        finally
        {
            Directory.Delete(tempFolder, recursive: true);
        }
    }

    [Fact]
    public async Task ProcessLargeFile_MemoryStaysWithinBounds()
    {
        // Arrange
        var tempFolder = CreateTempFolderWithLargeFile("large_technical_manual.txt");
        var process = Process.GetCurrentProcess();
        long baselineMemory = process.WorkingSet64;

        try
        {
            var processId = await StartProcessForFolder(tempFolder);
            await WaitForCompletion(processId, timeoutSeconds: 60);

            // Act
            process.Refresh();
            long currentMemory = process.WorkingSet64;
            long memoryIncrease = currentMemory - baselineMemory;

            // Assert - memory increase should be reasonable (less than 500MB for a 1MB file)
            memoryIncrease.Should().BeLessThan(500L * 1024 * 1024,
                "processing a 1MB file should not consume excessive memory");
        }
        finally
        {
            Directory.Delete(tempFolder, recursive: true);
        }
    }

    [Fact]
    public async Task ProcessLargeFile_CompletesWithinReasonableTime()
    {
        // Arrange
        var tempFolder = CreateTempFolderWithLargeFile("large_encyclopedia.txt");
        try
        {
            var stopwatch = Stopwatch.StartNew();

            // Act
            var processId = await StartProcessForFolder(tempFolder);
            await WaitForCompletion(processId, timeoutSeconds: 30);

            stopwatch.Stop();

            // Assert - should complete within 30 seconds for a 1MB file
            stopwatch.Elapsed.TotalSeconds.Should().BeLessThan(30,
                "a 1MB file should be processed within 30 seconds");
        }
        finally
        {
            Directory.Delete(tempFolder, recursive: true);
        }
    }

    [Fact]
    public async Task ProcessMultipleLargeFiles_Concurrently_AllComplete()
    {
        // Arrange - create separate folders each with a large file
        var folders = new List<string>();
        var tasks = new List<Task<Guid>>();

        try
        {
            for (int i = 0; i < 3; i++)
            {
                var folder = CreateTempFolderWithLargeFile(
                    i % 2 == 0 ? "large_encyclopedia.txt" : "large_technical_manual.txt");
                folders.Add(folder);
                tasks.Add(StartProcessForFolder(folder));
            }

            var processIds = await Task.WhenAll(tasks);

            // Act - wait for all to complete
            var completionTasks = processIds.Select(id => WaitForCompletion(id, timeoutSeconds: 120));
            var results = await Task.WhenAll(completionTasks);

            // Assert
            results.Should().AllSatisfy(r =>
            {
                r.Should().NotBeNull();
                r!.Status.Should().Be(ProcessStatus.COMPLETED);
            });
        }
        finally
        {
            foreach (var folder in folders)
            {
                if (Directory.Exists(folder))
                    Directory.Delete(folder, recursive: true);
            }
        }
    }

    private string CreateTempFolderWithLargeFile(string sourceFileName)
    {
        var tempFolder = Path.Combine(Path.GetTempPath(), $"LargeFileTest_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempFolder);

        var sourcePath = Path.Combine(_factory.TestDataPath, sourceFileName);
        var destPath = Path.Combine(tempFolder, sourceFileName);
        File.Copy(sourcePath, destPath);

        return tempFolder;
    }

    private async Task<Guid> StartProcessForFolder(string folderPath)
    {
        var request = new StartProcessRequest
        {
            FolderPath = folderPath,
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
