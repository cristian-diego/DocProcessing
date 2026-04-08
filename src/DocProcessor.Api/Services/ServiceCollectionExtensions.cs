using DocProcessor.Api.Data;
using DocProcessor.Shared.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DocProcessor.Api.Services;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDocProcessingServices(this IServiceCollection services)
    {
        services.AddSingleton<IFileScanner, FileScanner>();
        services.AddSingleton<IDocumentAnalyzer, DocumentAnalyzer>();
        services.AddSingleton<IProcessManager, ProcessManager>();
        services.AddTransient<IProcessingEngine, BatchProcessingEngine>();

        return services;
    }

    public static IServiceCollection AddDocProcessingData(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlite(connectionString));

        return services;
    }
}
