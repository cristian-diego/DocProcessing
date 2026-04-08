using System.Diagnostics;

namespace DocProcessor.PlaywrightTests;

/// <summary>
/// Shared fixture that launches the API and Web applications, configures a headless
/// Chromium browser, and exposes an <see cref="IPage"/> for each test.
/// Implements <see cref="IAsyncLifetime"/> so xUnit manages its lifecycle automatically.
/// </summary>
public sealed class PlaywrightFixture : IAsyncLifetime
{
    private IPlaywright? _playwright;
    private IBrowser? _browser;
    private Process? _apiProcess;
    private Process? _webProcess;

    /// <summary>Base URL for the Web (Blazor) frontend.</summary>
    public string WebBaseUrl { get; } = Environment.GetEnvironmentVariable("WEB_BASE_URL") ?? "http://localhost:5001";

    /// <summary>Base URL for the API backend.</summary>
    public string ApiBaseUrl { get; } = Environment.GetEnvironmentVariable("API_BASE_URL") ?? "http://localhost:5000";

    /// <summary>
    /// Creates a new browser context and page. Each test should call this to get an
    /// isolated page instance.
    /// </summary>
    public async Task<IPage> CreatePageAsync()
    {
        if (_browser is null)
        {
            throw new InvalidOperationException("Browser has not been initialized. Ensure InitializeAsync has been called.");
        }

        var context = await _browser.NewContextAsync(new BrowserNewContextOptions
        {
            IgnoreHTTPSErrors = true
        }).ConfigureAwait(false);

        return await context.NewPageAsync().ConfigureAwait(false);
    }

    public async Task InitializeAsync()
    {
        // Start API if not already running externally
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("SKIP_APP_LAUNCH")))
        {
            _apiProcess = StartDotnetProject("src/DocProcessor.Api/DocProcessor.Api.csproj", 5000);
            _webProcess = StartDotnetProject("src/DocProcessor.Web/DocProcessor.Web.csproj", 5001);

            // Wait for applications to be ready
            await WaitForAppReady(ApiBaseUrl + "/health", TimeSpan.FromSeconds(30)).ConfigureAwait(false);
            await WaitForAppReady(WebBaseUrl, TimeSpan.FromSeconds(30)).ConfigureAwait(false);
        }

        // Initialize Playwright + Chromium
        _playwright = await Playwright.CreateAsync().ConfigureAwait(false);
        _browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = true
        }).ConfigureAwait(false);
    }

    public async Task DisposeAsync()
    {
        if (_browser is not null)
        {
            await _browser.CloseAsync().ConfigureAwait(false);
        }

        _playwright?.Dispose();

        StopProcess(_webProcess);
        StopProcess(_apiProcess);
    }

    private static Process StartDotnetProject(string projectRelativePath, int port)
    {
        var solutionRoot = FindSolutionRoot();
        var projectPath = Path.Combine(solutionRoot, projectRelativePath);

        var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments = $"run --project \"{projectPath}\" --no-build",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                Environment =
                {
                    ["ASPNETCORE_URLS"] = $"http://localhost:{port}",
                    ["ASPNETCORE_ENVIRONMENT"] = "Development"
                }
            }
        };

        process.Start();
        return process;
    }

    private static async Task WaitForAppReady(string url, TimeSpan timeout)
    {
        using var httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
        var stopwatch = Stopwatch.StartNew();

        while (stopwatch.Elapsed < timeout)
        {
            try
            {
                var response = await httpClient.GetAsync(url).ConfigureAwait(false);
                if (response.IsSuccessStatusCode)
                {
                    return;
                }
            }
            catch (Exception) when (stopwatch.Elapsed < timeout)
            {
                // Expected while the app is starting
            }

            await Task.Delay(500).ConfigureAwait(false);
        }

        throw new TimeoutException($"Application at {url} did not become ready within {timeout.TotalSeconds}s");
    }

    private static void StopProcess(Process? process)
    {
        if (process is null || process.HasExited)
        {
            return;
        }

        try
        {
            process.Kill(entireProcessTree: true);
            process.WaitForExit(5000);
        }
        catch (InvalidOperationException)
        {
            // Process already exited
        }
        finally
        {
            process.Dispose();
        }
    }

    private static string FindSolutionRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (directory.GetFiles("DocProcessing.sln").Length > 0)
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        // Fallback: assume running from repo root
        return Directory.GetCurrentDirectory();
    }
}
