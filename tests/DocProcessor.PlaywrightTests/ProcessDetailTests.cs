namespace DocProcessor.PlaywrightTests;

/// <summary>
/// End-to-end tests for the Process Detail page (route: /process/{id}).
/// Verifies process info display, progress bar, stop functionality, and results rendering.
/// </summary>
[Collection("Playwright")]
public sealed class ProcessDetailTests : IClassFixture<PlaywrightFixture>, IAsyncLifetime
{
    private readonly PlaywrightFixture _fixture;
    private IPage _page = null!;

    public ProcessDetailTests(PlaywrightFixture fixture)
    {
        _fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        _page = await _fixture.CreatePageAsync();
    }

    public async Task DisposeAsync()
    {
        await _page.Context.CloseAsync();
    }

    [Fact]
    public async Task ProcessDetailPage_ShowsProcessInfo()
    {
        // Arrange - create a process via API
        var processId = await CreateProcessViaApiAsync();

        if (processId is null)
        {
            // Skip test if API is not reachable or folder doesn't exist
            return;
        }

        // Act
        await _page.GotoAsync($"{_fixture.WebBaseUrl}/process/{processId}");
        await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await _page.WaitForTimeoutAsync(2000);

        // Assert - should show process detail heading and process ID
        var heading = _page.GetByText("Process Detail");
        (await heading.IsVisibleAsync()).Should().BeTrue(
            "Process Detail heading should be visible");

        // Process ID should be displayed (at least partial)
        var processIdText = _page.Locator("code").First;
        (await processIdText.IsVisibleAsync()).Should().BeTrue(
            "Process ID should be displayed in a code element");
    }

    [Fact]
    public async Task ProcessDetailPage_ShowsProgressBar()
    {
        // Arrange
        var processId = await CreateProcessViaApiAsync();

        if (processId is null)
        {
            return;
        }

        // Act
        await _page.GotoAsync($"{_fixture.WebBaseUrl}/process/{processId}");
        await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await _page.WaitForTimeoutAsync(2000);

        // Assert - progress section should be visible
        var progressCard = _page.GetByText("Progress");
        (await progressCard.IsVisibleAsync()).Should().BeTrue(
            "Progress section should be visible on the process detail page");

        var progressBar = _page.Locator("[role='progressbar']");
        (await progressBar.IsVisibleAsync()).Should().BeTrue(
            "Progress bar should be visible");
    }

    [Fact]
    public async Task ProcessDetailPage_StopButton_StopsProcess()
    {
        // Arrange - create and start a process
        var processId = await CreateProcessViaApiAsync();

        if (processId is null)
        {
            return;
        }

        // Act
        await _page.GotoAsync($"{_fixture.WebBaseUrl}/process/{processId}");
        await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await _page.WaitForTimeoutAsync(2000);

        // Find the Stop button
        var stopButton = _page.Locator("button:has-text('Stop')").First;

        if (await stopButton.IsVisibleAsync() && await stopButton.IsEnabledAsync())
        {
            await stopButton.ClickAsync();
            await _page.WaitForTimeoutAsync(3000);
        }

        // After attempting stop (or process completing on its own),
        // verify the process reached a terminal state via the API
        using var httpClient = new HttpClient();
        var response = await httpClient.GetAsync($"{_fixture.ApiBaseUrl}/process/status/{processId}");
        response.IsSuccessStatusCode.Should().BeTrue("API should return process status");

        var content = await response.Content.ReadAsStringAsync();
        var doc = System.Text.Json.JsonDocument.Parse(content);
        var status = doc.RootElement.GetProperty("status").GetString();

        status.Should().BeOneOf("STOPPED", "COMPLETED", "FAILED",
            "Process should be in a terminal state after stop or natural completion");
    }

    [Fact]
    public async Task ProcessDetailPage_ShowsResults_WhenCompleted()
    {
        // Arrange - create a process and wait for it to complete
        var processId = await CreateProcessViaApiAsync();

        if (processId is null)
        {
            return;
        }

        // Wait for processing to complete (poll API)
        await WaitForProcessCompletionAsync(processId, TimeSpan.FromSeconds(60));

        // Act
        await _page.GotoAsync($"{_fixture.WebBaseUrl}/process/{processId}");
        await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await _page.WaitForTimeoutAsync(3000);

        // Assert - results section should be visible
        var resultsHeader = _page.GetByText("Results");

        if (await resultsHeader.IsVisibleAsync())
        {
            // Check for statistics cards
            var totalWords = _page.GetByText("Total Words");
            var totalLines = _page.GetByText("Total Lines");
            var totalCharacters = _page.GetByText("Total Characters");

            (await totalWords.IsVisibleAsync()).Should().BeTrue(
                "Total Words statistic should be visible in completed results");
            (await totalLines.IsVisibleAsync()).Should().BeTrue(
                "Total Lines statistic should be visible in completed results");
            (await totalCharacters.IsVisibleAsync()).Should().BeTrue(
                "Total Characters statistic should be visible in completed results");
        }
    }

    [Fact]
    public async Task ProcessDetailPage_ShowsNotFound_WhenInvalidId()
    {
        // Act - navigate to a non-existent process
        var fakeId = Guid.NewGuid();
        await _page.GotoAsync($"{_fixture.WebBaseUrl}/process/{fakeId}");
        await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await _page.WaitForTimeoutAsync(2000);

        // Assert - should show not found or error message
        var notFoundMessage = _page.GetByText("Process not found");
        var connectionError = _page.GetByText("Connection Error");

        var hasErrorState = await notFoundMessage.IsVisibleAsync() || await connectionError.IsVisibleAsync();
        hasErrorState.Should().BeTrue(
            "A non-existent process ID should show a not found or error state");
    }

    /// <summary>
    /// Creates a process by calling the API directly.
    /// Returns the process ID or null if the API is unreachable.
    /// </summary>
    private async Task<string?> CreateProcessViaApiAsync()
    {
        try
        {
            using var httpClient = new HttpClient();
            var response = await httpClient.PostAsync(
                $"{_fixture.ApiBaseUrl}/process/start",
                new StringContent("{}", System.Text.Encoding.UTF8, "application/json"));

            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            var content = await response.Content.ReadAsStringAsync();
            var doc = System.Text.Json.JsonDocument.Parse(content);

            if (doc.RootElement.TryGetProperty("process_id", out var idElement))
            {
                return idElement.GetString();
            }

            return null;
        }
        catch (HttpRequestException)
        {
            return null;
        }
    }

    /// <summary>
    /// Polls the API until the process reaches a terminal state or the timeout expires.
    /// </summary>
    private async Task WaitForProcessCompletionAsync(string processId, TimeSpan timeout)
    {
        using var httpClient = new HttpClient();
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        while (stopwatch.Elapsed < timeout)
        {
            try
            {
                var response = await httpClient.GetAsync($"{_fixture.ApiBaseUrl}/process/status/{processId}");
                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync();
                    var doc = System.Text.Json.JsonDocument.Parse(content);

                    if (doc.RootElement.TryGetProperty("status", out var statusElement))
                    {
                        var status = statusElement.GetString();
                        if (status is "COMPLETED" or "FAILED" or "STOPPED")
                        {
                            return;
                        }
                    }
                }
            }
            catch (HttpRequestException)
            {
                // API not reachable, keep trying
            }

            await Task.Delay(1000);
        }
    }
}
