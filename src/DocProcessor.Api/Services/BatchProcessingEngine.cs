using DocProcessor.Shared.DTOs;
using DocProcessor.Shared.Interfaces;
using Microsoft.Extensions.Logging;

namespace DocProcessor.Api.Services;

public sealed class BatchProcessingEngine(
    IDocumentAnalyzer documentAnalyzer,
    ILogger<BatchProcessingEngine> logger) : IProcessingEngine
{
    private const int DefaultBatchSize = 5;

    public async Task<IReadOnlyList<DocumentStats>> ProcessBatchAsync(
        IReadOnlyList<FileInfo> files,
        int batchSize,
        Guid processId,
        IProgress<(int processed, int total)> progress,
        CancellationToken cancellationToken = default)
    {
        int effectiveBatchSize = batchSize > 0 ? batchSize : DefaultBatchSize;
        var allResults = new List<DocumentStats>();
        int totalFiles = files.Count;
        int processedCount = 0;

        logger.LogInformation("Starting batch processing of {TotalFiles} files with batch size {BatchSize} for process {ProcessId}",
            totalFiles, effectiveBatchSize, processId);

        var batches = files
            .Select(static (file, index) => (file, index))
            .Chunk(effectiveBatchSize);

        foreach (var batch in batches)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var tasks = batch.Select(async item =>
            {
                try
                {
                    return await documentAnalyzer.AnalyzeAsync(item.file.FullName, cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
#pragma warning disable CA1031 // Catch more specific exception type - per-file errors must not fail the batch
                catch (Exception ex)
#pragma warning restore CA1031
                {
                    logger.LogWarning(ex, "Error processing file {FileName} in process {ProcessId}", item.file.Name, processId);
                    return new DocumentStats(
                        FileName: item.file.Name,
                        FilePath: item.file.FullName,
                        FileSizeBytes: item.file.Length,
                        WordCount: 0,
                        LineCount: 0,
                        CharacterCount: 0,
                        MostFrequentWords: []);
                }
            });

            var batchResults = await Task.WhenAll(tasks).ConfigureAwait(false);
            allResults.AddRange(batchResults);

            processedCount += batch.Length;
            progress.Report((processedCount, totalFiles));

            logger.LogInformation("Batch completed: {Processed}/{Total} files for process {ProcessId}",
                processedCount, totalFiles, processId);
        }

        return allResults;
    }
}
