using DocProcessor.Api.Data;
using DocProcessor.Api.Endpoints;
using DocProcessor.Api.Hubs;
using DocProcessor.Api.Options;
using DocProcessor.Api.Services;
using DocProcessor.Shared.Interfaces;
using Microsoft.EntityFrameworkCore;
using Serilog;
using Serilog.Events;

// Serilog bootstrap
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    Log.Information("Starting DocProcessor API");

    var builder = WebApplication.CreateBuilder(args);

    // Serilog from configuration
    builder.Host.UseSerilog((context, services, configuration) => configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .Enrich.WithMachineName()
        .Enrich.WithThreadId());

    // Options pattern
    builder.Services.Configure<ProcessingOptions>(builder.Configuration.GetSection(ProcessingOptions.SectionName));
    builder.Services.Configure<OllamaOptions>(builder.Configuration.GetSection(OllamaOptions.SectionName));
    builder.Services.Configure<UploadOptions>(builder.Configuration.GetSection(UploadOptions.SectionName));

    // Data layer
    string connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
        ?? "Data Source=docprocessing.db";
    builder.Services.AddDocProcessingData(connectionString);

    // Core services (from Agent 1)
    builder.Services.AddDocProcessingServices();

    // Ollama summary service with typed HttpClient
    builder.Services.AddHttpClient<IOllamaSummaryService, OllamaSummaryService>((sp, client) =>
    {
        var ollamaOptions = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<OllamaOptions>>().Value;
        client.BaseAddress = new Uri(ollamaOptions.Endpoint);
        client.Timeout = TimeSpan.FromSeconds(ollamaOptions.TimeoutSeconds);
    });

    // SignalR
    builder.Services.AddSignalR();
    builder.Services.AddSingleton<IProcessNotifier, SignalRProcessNotifier>();

    // CORS for Blazor frontend
    builder.Services.AddCors(options =>
    {
        options.AddDefaultPolicy(policy =>
        {
            policy.WithOrigins(
                    "http://localhost:5173",
                    "https://localhost:5173",
                    "http://localhost:5000",
                    "https://localhost:5001",
                    "http://web:8080",
                    "http://api:8080")
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials();
        });
    });

    // Swagger/OpenAPI
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(options =>
    {
        options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
        {
            Title = "DocProcessor API",
            Version = "v1",
            Description = "Document Processing System API - analyze text files with AI-powered summaries"
        });

        var xmlFilename = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
        var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFilename);
        if (File.Exists(xmlPath))
        {
            options.IncludeXmlComments(xmlPath);
        }
    });

    var app = builder.Build();

    // Ensure database is created
    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.EnsureCreatedAsync().ConfigureAwait(false);
    }

    // Middleware pipeline
    app.UseSerilogRequestLogging();

    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "DocProcessor API v1");
        options.RoutePrefix = "swagger";
    });

    app.UseCors();

    // Map endpoints
    app.MapProcessEndpoints();
    app.MapFileEndpoints();

    // Map SignalR hub
    app.MapHub<ProcessHub>("/hubs/process");

    // Health check
    app.MapGet("/health", () => TypedResults.Ok(new { status = "healthy" }))
       .ExcludeFromDescription();

    await app.RunAsync().ConfigureAwait(false);
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    await Log.CloseAndFlushAsync().ConfigureAwait(false);
}

// Make Program accessible for integration tests
public partial class Program;
