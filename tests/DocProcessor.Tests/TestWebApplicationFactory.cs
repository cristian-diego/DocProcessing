using DocProcessor.Api.Data;
using DocProcessor.Api.Options;
using DocProcessor.Shared.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DocProcessor.Tests;

public class TestWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _testDataPath;
    private readonly string _dbPath;

    public TestWebApplicationFactory()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"docprocessor_test_{Guid.NewGuid():N}.db");

        // Resolve testdata path relative to the solution root
        var baseDir = AppContext.BaseDirectory;
        var solutionDir = FindSolutionDirectory(baseDir);
        _testDataPath = Path.Combine(solutionDir, "testdata");
    }

    public string TestDataPath => _testDataPath;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            // Remove the existing DbContext registration
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<AppDbContext>();

            // Use file-based SQLite with WAL mode for concurrency support
            var connectionString = $"Data Source={_dbPath};Cache=Shared";
            services.AddDbContext<AppDbContext>(options =>
            {
                options.UseSqlite(connectionString);
            });

            // Configure test-specific options
            services.Configure<ProcessingOptions>(opts =>
            {
                opts.DefaultFolder = _testDataPath;
                opts.DefaultBatchSize = 5;
                opts.MaxConcurrentProcesses = 5;
            });

            services.Configure<UploadOptions>(opts =>
            {
                opts.UploadPath = Path.Combine(Path.GetTempPath(), $"DocProcessorTests_{Guid.NewGuid():N}");
                opts.MaxFileSizeMb = 10;
            });

            services.Configure<OllamaOptions>(opts =>
            {
                opts.Endpoint = "http://localhost:11434";
                opts.TimeoutSeconds = 5;
            });

            // Replace IOllamaSummaryService with a fake
            services.RemoveAll<IOllamaSummaryService>();
            var httpClientDescriptors = services
                .Where(d => d.ImplementationType?.FullName?.Contains("OllamaSummaryService") == true)
                .ToList();
            foreach (var d in httpClientDescriptors)
            {
                services.Remove(d);
            }
            services.AddSingleton<IOllamaSummaryService, FakeOllamaSummaryService>();
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            // Clean up the temporary database file
            try
            {
                if (File.Exists(_dbPath)) File.Delete(_dbPath);
                if (File.Exists(_dbPath + "-wal")) File.Delete(_dbPath + "-wal");
                if (File.Exists(_dbPath + "-shm")) File.Delete(_dbPath + "-shm");
            }
            catch
            {
                // Best effort cleanup
            }
        }
    }

    private static string FindSolutionDirectory(string startDir)
    {
        var dir = startDir;
        while (!string.IsNullOrEmpty(dir))
        {
            if (File.Exists(Path.Combine(dir, "DocProcessing.sln")))
            {
                return dir;
            }
            dir = Path.GetDirectoryName(dir);
        }

        // Fallback: go up from bin/Debug/net9.0
        return Path.GetFullPath(Path.Combine(startDir, "..", "..", "..", "..", ".."));
    }
}
