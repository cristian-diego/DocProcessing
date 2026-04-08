using DocProcessor.Shared.DTOs;

namespace DocProcessor.Shared.Interfaces;

public interface IDocumentAnalyzer
{
    Task<DocumentStats> AnalyzeAsync(string filePath, CancellationToken cancellationToken = default);
}
