namespace DocProcessor.PlaywrightTests;

/// <summary>
/// End-to-end tests for the Upload page (route: /upload).
/// Verifies page loading, file selection, validation, and upload flows.
/// </summary>
[Collection("Playwright")]
public sealed class UploadTests : IClassFixture<PlaywrightFixture>, IAsyncLifetime
{
    private readonly PlaywrightFixture _fixture;
    private IPage _page = null!;

    public UploadTests(PlaywrightFixture fixture)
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
    public async Task UploadPage_LoadsSuccessfully()
    {
        // Act
        var response = await _page.GotoAsync($"{_fixture.WebBaseUrl}/upload");

        // Assert
        response.Should().NotBeNull();
        response!.Status.Should().Be(200);

        var heading = _page.GetByRole(AriaRole.Heading, new() { Name = "Upload Files" });
        (await heading.IsVisibleAsync()).Should().BeTrue("Upload Files heading should be visible");
    }

    [Fact]
    public async Task UploadPage_AcceptsTxtFiles()
    {
        // Arrange
        await _page.GotoAsync($"{_fixture.WebBaseUrl}/upload");
        await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        // Create a temporary .txt file
        var tempFile = Path.Combine(Path.GetTempPath(), "playwright_test_upload.txt");
        await File.WriteAllTextAsync(tempFile, "This is a test document for Playwright E2E testing.");

        try
        {
            // Act - select the file via the file input
            var fileInput = _page.Locator("input[type='file']");
            await fileInput.SetInputFilesAsync(tempFile);

            // Wait for Blazor to process the file selection
            await _page.WaitForTimeoutAsync(1000);

            // Assert - the file should appear in the selected files list
            var selectedFile = _page.GetByText("playwright_test_upload.txt");
            (await selectedFile.IsVisibleAsync()).Should().BeTrue(
                "Selected .txt file should appear in the file list");

            // The upload button should be visible
            var uploadButton = _page.Locator("button:has-text('Upload')");
            (await uploadButton.IsVisibleAsync()).Should().BeTrue(
                "Upload button should be visible after selecting files");
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    [Fact]
    public async Task UploadPage_RejectsNonTxtFiles()
    {
        // Arrange
        await _page.GotoAsync($"{_fixture.WebBaseUrl}/upload");
        await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        // Create a non-.txt file
        var tempFile = Path.Combine(Path.GetTempPath(), "playwright_test_invalid.pdf");
        await File.WriteAllTextAsync(tempFile, "fake pdf content");

        try
        {
            // Act - try to select the non-.txt file
            var fileInput = _page.Locator("input[type='file']");
            await fileInput.SetInputFilesAsync(tempFile);

            // Wait for Blazor validation
            await _page.WaitForTimeoutAsync(1000);

            // Assert - validation error should appear or file should not be in the list
            var errorMessage = _page.GetByText("not a .txt file");
            var hasError = await errorMessage.IsVisibleAsync();

            // Either there's a validation error or the file input's accept attribute filtered it
            var acceptAttr = await fileInput.GetAttributeAsync("accept");
            (hasError || acceptAttr == ".txt").Should().BeTrue(
                "Non-.txt files should be rejected via validation or input accept attribute");
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    [Fact]
    public async Task UploadPage_ShowsUploadedFilesList()
    {
        // Arrange
        await _page.GotoAsync($"{_fixture.WebBaseUrl}/upload");
        await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var tempFile = Path.Combine(Path.GetTempPath(), "playwright_test_list.txt");
        await File.WriteAllTextAsync(tempFile, "Content for uploaded files list test.");

        try
        {
            // Act - select and upload
            var fileInput = _page.Locator("input[type='file']");
            await fileInput.SetInputFilesAsync(tempFile);
            await _page.WaitForTimeoutAsync(1000);

            // Click upload
            var uploadButton = _page.Locator("button:has-text('Upload')").First;
            if (await uploadButton.IsVisibleAsync() && await uploadButton.IsEnabledAsync())
            {
                await uploadButton.ClickAsync();

                // Wait for upload to complete
                await _page.WaitForTimeoutAsync(3000);

                // Assert - should show upload results
                var uploadComplete = _page.GetByText("Upload complete");
                var uploadedBadge = _page.GetByText("Uploaded", new() { Exact = true });
                var hasResults = await uploadComplete.IsVisibleAsync() || await uploadedBadge.IsVisibleAsync();

                hasResults.Should().BeTrue(
                    "After uploading, the page should display upload results");
            }
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    [Fact]
    public async Task UploadPage_StartsProcessing_AfterUpload()
    {
        // Arrange
        await _page.GotoAsync($"{_fixture.WebBaseUrl}/upload");
        await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var tempFile = Path.Combine(Path.GetTempPath(), "playwright_test_process.txt");
        await File.WriteAllTextAsync(tempFile, "Content for processing test with enough words to analyze.");

        try
        {
            // Act - upload file
            var fileInput = _page.Locator("input[type='file']");
            await fileInput.SetInputFilesAsync(tempFile);
            await _page.WaitForTimeoutAsync(1000);

            var uploadButton = _page.Locator("button:has-text('Upload')").First;
            if (await uploadButton.IsVisibleAsync() && await uploadButton.IsEnabledAsync())
            {
                await uploadButton.ClickAsync();
                await _page.WaitForTimeoutAsync(3000);

                // Click "Start Processing"
                var startButton = _page.Locator("button:has-text('Start Processing')");
                if (await startButton.IsVisibleAsync())
                {
                    await startButton.ClickAsync();

                    // Assert - should navigate to the process detail page
                    await _page.WaitForURLAsync(
                        new System.Text.RegularExpressions.Regex("/process/"),
                        new PageWaitForURLOptions { Timeout = 10_000 });
                    _page.Url.Should().Contain("/process/");
                }
            }
        }
        finally
        {
            File.Delete(tempFile);
        }
    }
}
