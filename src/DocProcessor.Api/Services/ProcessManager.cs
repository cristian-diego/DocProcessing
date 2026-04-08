using System.Collections.Concurrent;
using System.Text.Json;
using DocProcessor.Api.Data;
using DocProcessor.Shared.DTOs;
using DocProcessor.Shared.Enums;
using DocProcessor.Shared.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DocProcessor.Api.Services;

public sealed class ProcessManager : IProcessManager, IDisposable
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ConcurrentDictionary<Guid, CancellationTokenSource> _cancellationTokens = new();
    private readonly SemaphoreSlim _lock = new(1, 1);

    private static readonly HashSet<(ProcessStatus From, ProcessStatus To)> ValidTransitions =
    [
        (ProcessStatus.PENDING, ProcessStatus.RUNNING),
        (ProcessStatus.RUNNING, ProcessStatus.PAUSED),
        (ProcessStatus.RUNNING, ProcessStatus.COMPLETED),
        (ProcessStatus.RUNNING, ProcessStatus.FAILED),
        (ProcessStatus.RUNNING, ProcessStatus.STOPPED),
        (ProcessStatus.PAUSED, ProcessStatus.RUNNING),
        (ProcessStatus.PAUSED, ProcessStatus.STOPPED),
    ];

    public ProcessManager(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    public async Task<Guid> CreateProcessAsync(string folderPath, int batchSize, CancellationToken cancellationToken = default)
    {
        var entity = new ProcessEntity
        {
            Id = Guid.NewGuid(),
            Status = ProcessStatus.PENDING,
            FolderPath = folderPath,
            BatchSize = batchSize,
            CreatedAt = DateTime.UtcNow
        };

        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Processes.Add(entity);
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return entity.Id;
    }

    public async Task<ProcessResponse?> GetProcessAsync(Guid processId, CancellationToken cancellationToken = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var entity = await db.Processes
            .AsNoTracking()
            .Include(p => p.Result)
            .FirstOrDefaultAsync(p => p.Id == processId, cancellationToken)
            .ConfigureAwait(false);

        return entity is null ? null : MapToResponse(entity);
    }

    public async Task<IReadOnlyList<ProcessResponse>> GetAllProcessesAsync(CancellationToken cancellationToken = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var entities = await db.Processes
            .AsNoTracking()
            .Include(p => p.Result)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return entities.Select(MapToResponse).ToArray();
    }

    public async Task<bool> UpdateStatusAsync(Guid processId, ProcessStatus status, CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var entity = await db.Processes.FindAsync([processId], cancellationToken).ConfigureAwait(false);
            if (entity is null) return false;

            if (!ValidTransitions.Contains((entity.Status, status)))
            {
                return false;
            }

            entity.Status = status;

            if (status == ProcessStatus.RUNNING && entity.StartedAt is null)
            {
                entity.StartedAt = DateTime.UtcNow;
            }

            if (status is ProcessStatus.COMPLETED or ProcessStatus.FAILED or ProcessStatus.STOPPED)
            {
                entity.CompletedAt = DateTime.UtcNow;
            }

            await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            return true;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task UpdateProgressAsync(Guid processId, int processedFiles, int totalFiles, CancellationToken cancellationToken = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var entity = await db.Processes.FindAsync([processId], cancellationToken).ConfigureAwait(false);
        if (entity is null) return;

        entity.ProcessedFiles = processedFiles;
        entity.TotalFiles = totalFiles;

        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task SaveResultsAsync(Guid processId, IReadOnlyList<DocumentStats> results, CancellationToken cancellationToken = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        int totalWords = results.Sum(r => r.WordCount);
        int totalLines = results.Sum(r => r.LineCount);
        int totalChars = results.Sum(r => r.CharacterCount);

        var allWords = results
            .SelectMany(r => r.MostFrequentWords)
            .GroupBy(w => w.Word, StringComparer.OrdinalIgnoreCase)
            .Select(g => new WordFrequency(g.Key, g.Sum(w => w.Count)))
            .OrderByDescending(w => w.Count)
            .Take(10)
            .ToArray();

        var filesProcessed = results.Select(r => new FileProcessedInfo
        {
            FileName = r.FileName,
            WordCount = r.WordCount,
            LineCount = r.LineCount,
            CharacterCount = r.CharacterCount
        }).ToArray();

        var existing = await db.ProcessResults
            .FirstOrDefaultAsync(r => r.ProcessId == processId, cancellationToken)
            .ConfigureAwait(false);

        if (existing is not null)
        {
            existing.TotalWords = totalWords;
            existing.TotalLines = totalLines;
            existing.TotalCharacters = totalChars;
            existing.MostFrequentWordsJson = JsonSerializer.Serialize(allWords);
            existing.FilesProcessedJson = JsonSerializer.Serialize(filesProcessed);
        }
        else
        {
            db.ProcessResults.Add(new ProcessResultEntity
            {
                Id = Guid.NewGuid(),
                ProcessId = processId,
                TotalWords = totalWords,
                TotalLines = totalLines,
                TotalCharacters = totalChars,
                MostFrequentWordsJson = JsonSerializer.Serialize(allWords),
                FilesProcessedJson = JsonSerializer.Serialize(filesProcessed)
            });
        }

        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task SetErrorAsync(Guid processId, string errorMessage, CancellationToken cancellationToken = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var entity = await db.Processes.FindAsync([processId], cancellationToken).ConfigureAwait(false);
        if (entity is null) return;

        entity.ErrorMessage = errorMessage;
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public CancellationTokenSource GetOrCreateCancellationToken(Guid processId)
    {
        return _cancellationTokens.GetOrAdd(processId, static _ => new CancellationTokenSource());
    }

    public bool TryCancelProcess(Guid processId)
    {
        if (!_cancellationTokens.TryRemove(processId, out var cts))
        {
            return false;
        }

        cts.Cancel();
        cts.Dispose();
        return true;
    }

    public void Dispose()
    {
        foreach (var cts in _cancellationTokens.Values)
        {
            cts.Cancel();
            cts.Dispose();
        }
        _cancellationTokens.Clear();
        _lock.Dispose();
    }

    private static ProcessResponse MapToResponse(ProcessEntity entity)
    {
        int percentage = entity.TotalFiles > 0
            ? (int)((double)entity.ProcessedFiles / entity.TotalFiles * 100)
            : 0;

        ProcessResults? results = null;
        if (entity.Result is not null)
        {
            var words = JsonSerializer.Deserialize<List<WordFrequency>>(entity.Result.MostFrequentWordsJson) ?? [];
            var files = JsonSerializer.Deserialize<List<FileProcessedInfo>>(entity.Result.FilesProcessedJson) ?? [];

            results = new ProcessResults
            {
                TotalWords = entity.Result.TotalWords,
                TotalLines = entity.Result.TotalLines,
                TotalCharacters = entity.Result.TotalCharacters,
                MostFrequentWords = words,
                FilesProcessed = files,
                Summary = entity.Result.Summary
            };
        }

        DateTime? estimatedCompletion = null;
        if (entity is { Status: ProcessStatus.RUNNING, StartedAt: not null, ProcessedFiles: > 0 and var processed, TotalFiles: > 0 })
        {
            var elapsed = DateTime.UtcNow - entity.StartedAt.Value;
            int remaining = entity.TotalFiles - processed;
            var perFile = elapsed / processed;
            estimatedCompletion = DateTime.UtcNow.Add(perFile * remaining);
        }

        return new ProcessResponse
        {
            ProcessId = entity.Id,
            Status = entity.Status,
            Progress = new ProgressInfo
            {
                TotalFiles = entity.TotalFiles,
                ProcessedFiles = entity.ProcessedFiles,
                Percentage = percentage
            },
            StartedAt = entity.StartedAt,
            EstimatedCompletion = estimatedCompletion,
            Results = results,
            ErrorMessage = entity.ErrorMessage
        };
    }
}
