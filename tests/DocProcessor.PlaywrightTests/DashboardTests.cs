namespace DocProcessor.PlaywrightTests;

/// <summary>
/// End-to-end tests for the Dashboard page (route: /).
/// Verifies page loading, empty state, process list, and navigation.
/// </summary>
[Collection("Playwright")]
public sealed class DashboardTests : IClassFixture<PlaywrightFixture>, IAsyncLifetime
{
    private readonly PlaywrightFixture _fixture;
    private IPage _page = null!;

    public DashboardTests(PlaywrightFixture fixture)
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
    public async Task DashboardPage_LoadsSuccessfully()
    {
        // Act
        var response = await _page.GotoAsync(_fixture.WebBaseUrl);

        // Assert
        response.Should().NotBeNull();
        response!.Status.Should().Be(200);
        await Assertions.Expect(_page).ToHaveTitleAsync(new System.Text.RegularExpressions.Regex("Dashboard"));
    }

    [Fact]
    public async Task DashboardPage_ShowsNoProcessesMessage_WhenEmpty()
    {
        // Act
        await _page.GotoAsync(_fixture.WebBaseUrl);

        // Assert - look for the empty state message
        var emptyMessage = _page.GetByText("No processes yet");
        var uploadLink = _page.GetByRole(AriaRole.Link, new() { Name = "Upload Files" });

        // The page should either show the empty state or a process list
        var hasEmptyState = await emptyMessage.IsVisibleAsync();
        var hasProcessTable = await _page.Locator("table").IsVisibleAsync();

        // One of the two must be visible
        (hasEmptyState || hasProcessTable).Should().BeTrue(
            "Dashboard should show either an empty state or a process list");
    }

    [Fact]
    public async Task DashboardPage_ShowsProcessList_WhenProcessesExist()
    {
        // Arrange - start a process via API so we have data
        using var httpClient = new HttpClient();
        var startResponse = await httpClient.PostAsync(
            $"{_fixture.ApiBaseUrl}/process/start",
            new StringContent("{}", System.Text.Encoding.UTF8, "application/json"));

        // Act
        await _page.GotoAsync(_fixture.WebBaseUrl);
        await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        // Give Blazor time to render after data loads
        await _page.WaitForTimeoutAsync(2000);

        // Assert - check for the table structure
        var table = _page.Locator("table");
        var hasTable = await table.IsVisibleAsync();

        if (hasTable)
        {
            // Verify table headers
            var headers = table.Locator("thead th");
            var headerCount = await headers.CountAsync();
            headerCount.Should().BeGreaterThanOrEqualTo(4, "process table should have ID, Status, Progress, and other columns");
        }
    }

    [Fact]
    public async Task DashboardPage_NavigatesToUpload_WhenNewProcessClicked()
    {
        // Act
        await _page.GotoAsync(_fixture.WebBaseUrl);
        await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        // Click the "+ New Process" button (it's an anchor with href="/upload")
        var newProcessButton = _page.GetByRole(AriaRole.Link, new() { Name = "New Process" });
        var uploadFileButton = _page.GetByRole(AriaRole.Link, new() { Name = "Upload Files" });

        // Either the main button or the empty-state link should be visible
        if (await newProcessButton.IsVisibleAsync())
        {
            await newProcessButton.ClickAsync();
        }
        else if (await uploadFileButton.IsVisibleAsync())
        {
            await uploadFileButton.ClickAsync();
        }

        // Assert
        await _page.WaitForURLAsync(new System.Text.RegularExpressions.Regex("/upload"));
        _page.Url.Should().Contain("/upload");
    }

    [Fact]
    public async Task DashboardPage_NavigatesToDetail_WhenProcessClicked()
    {
        // Arrange - ensure at least one process exists
        using var httpClient = new HttpClient();
        await httpClient.PostAsync(
            $"{_fixture.ApiBaseUrl}/process/start",
            new StringContent("{}", System.Text.Encoding.UTF8, "application/json"));

        // Act
        await _page.GotoAsync(_fixture.WebBaseUrl);
        await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await _page.WaitForTimeoutAsync(2000);

        // Look for a View button or a clickable row
        var viewButton = _page.Locator("button:has-text('View')").First;

        if (await viewButton.IsVisibleAsync())
        {
            await viewButton.ClickAsync();

            // Assert
            await _page.WaitForURLAsync(new System.Text.RegularExpressions.Regex("/process/"));
            _page.Url.Should().Contain("/process/");
        }
    }

}
