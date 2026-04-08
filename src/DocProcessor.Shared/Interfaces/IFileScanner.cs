namespace DocProcessor.Shared.Interfaces;

public interface IFileScanner
{
    Task<IReadOnlyList<FileInfo>> ScanForTextFilesAsync(string folderPath, CancellationToken cancellationToken = default);
}
