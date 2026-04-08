using DocProcessor.Api.Options;
using DocProcessor.Shared.DTOs;
using Microsoft.Extensions.Options;

namespace DocProcessor.Api.Endpoints;

/// <summary>
/// File upload and management endpoints.
/// </summary>
public static class FileEndpoints
{
    public static RouteGroupBuilder MapFileEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/files")
            .WithTags("Files")
            .WithOpenApi();

        group.MapPost("/upload", UploadFiles)
            .WithDescription("Upload one or more .txt files for processing")
            .Produces<IReadOnlyList<FileUploadResult>>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .DisableAntiforgery();

        return group;
    }

    /// <summary>
    /// Upload text files for processing.
    /// </summary>
    private static async Task<IResult> UploadFiles(
        IFormFileCollection files,
        IOptions<UploadOptions> uploadOptions,
        ILogger<FileUploadResult> logger)
    {
        if (files.Count == 0)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["files"] = ["No files were uploaded."]
            });
        }

        var opts = uploadOptions.Value;
        long maxSizeBytes = opts.MaxFileSizeMb * 1024L * 1024L;

        // Ensure upload directory exists
        var uploadPath = Path.GetFullPath(opts.UploadPath);
        Directory.CreateDirectory(uploadPath);

        var results = new List<FileUploadResult>();

        foreach (var file in files)
        {
            // Validate extension
            if (!Path.GetExtension(file.FileName).Equals(".txt", StringComparison.OrdinalIgnoreCase))
            {
                results.Add(new FileUploadResult
                {
                    FileName = file.FileName,
                    FileSize = file.Length,
                    SavedPath = string.Empty,
                    Success = false,
                    Error = "Only .txt files are allowed."
                });
                continue;
            }

            // Validate size
            if (file.Length > maxSizeBytes)
            {
                results.Add(new FileUploadResult
                {
                    FileName = file.FileName,
                    FileSize = file.Length,
                    SavedPath = string.Empty,
                    Success = false,
                    Error = $"File exceeds maximum size of {opts.MaxFileSizeMb}MB."
                });
                continue;
            }

            try
            {
                // Generate a safe file name
                string safeFileName = $"{Guid.NewGuid():N}_{Path.GetFileName(file.FileName)}";
                string filePath = Path.Combine(uploadPath, safeFileName);

                await using var stream = new FileStream(filePath, FileMode.Create);
                await file.CopyToAsync(stream).ConfigureAwait(false);

                results.Add(new FileUploadResult
                {
                    FileName = file.FileName,
                    FileSize = file.Length,
                    SavedPath = filePath,
                    Success = true
                });

                logger.LogInformation("File uploaded: {FileName} ({Size} bytes) -> {Path}",
                    file.FileName, file.Length, filePath);
            }
#pragma warning disable CA1031 // Catch more specific exception type - per-file errors should not fail batch
            catch (Exception ex)
#pragma warning restore CA1031
            {
                logger.LogError(ex, "Failed to save uploaded file {FileName}", file.FileName);
                results.Add(new FileUploadResult
                {
                    FileName = file.FileName,
                    FileSize = file.Length,
                    SavedPath = string.Empty,
                    Success = false,
                    Error = "Failed to save file."
                });
            }
        }

        return TypedResults.Ok<IReadOnlyList<FileUploadResult>>(results);
    }
}
