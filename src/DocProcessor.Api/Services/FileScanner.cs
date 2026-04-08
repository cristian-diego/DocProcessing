using DocProcessor.Shared.Interfaces;

namespace DocProcessor.Api.Services;

public sealed class FileScanner : IFileScanner
{
    public Task<IReadOnlyList<FileInfo>> ScanForTextFilesAsync(string folderPath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folderPath);

        var directory = new DirectoryInfo(folderPath);

        if (!directory.Exists)
        {
            return Task.FromResult<IReadOnlyList<FileInfo>>(Array.Empty<FileInfo>());
        }

        IReadOnlyList<FileInfo> files = directory
            .EnumerateFiles("*.txt", SearchOption.TopDirectoryOnly)
            .OrderBy(static f => f.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return Task.FromResult(files);
    }
}
