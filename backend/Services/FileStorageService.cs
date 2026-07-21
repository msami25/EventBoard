using EventBoard.Api.Dtos;
using EventBoard.Api.Interfaces;
using EventBoard.Api.Utilities;

namespace EventBoard.Api.Services;

/// <summary>
/// Validates uploaded images and stores them under the public uploads directory.
/// </summary>
public sealed class FileStorageService : IFileStorageService
{
    private const int DefaultBufferSize = 4096;
    private const string UnexpectedUploadError =
        "An unexpected error occurred during file upload.";
    private const string UploadsFolder = "uploads";
    private const string WebRootFolder = "wwwroot";

    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<FileStorageService> _logger;

    public FileStorageService(
        IWebHostEnvironment environment,
        ILogger<FileStorageService> logger)
    {
        ArgumentNullException.ThrowIfNull(environment);
        ArgumentNullException.ThrowIfNull(logger);

        _environment = environment;
        _logger = logger;
    }

    public async Task<FileUploadResultDto> UploadFileAsync(
        IFormFile file,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var validation = await FileValidator.ValidateAsync(file, cancellationToken);
            if (!validation.IsValid)
            {
                return HandleValidationFailure(validation.ErrorMessage);
            }

            var uploadsDirectory = ResolveUploadsDirectory();
            Directory.CreateDirectory(uploadsDirectory);

            var storedFileName = GenerateStoredFileName(file.FileName);
            var fullPath = Path.Combine(uploadsDirectory, storedFileName);
            await SaveFileAsync(file, fullPath, cancellationToken);

            var relativePath = BuildPublicRelativePath(storedFileName);
            _logger.LogInformation(
                "File uploaded successfully: {RelativePath}",
                relativePath);

            return FileUploadResultDto.Ok(relativePath);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Unexpected error during file upload");
            return FileUploadResultDto.Fail(UnexpectedUploadError);
        }
    }

    public Task DeleteFileAsync(string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            return Task.CompletedTask;
        }

        try
        {
            var uploadsDirectory = ResolveUploadsDirectory();
            var deletionTarget = ResolveDeletionTarget(relativePath, uploadsDirectory);
            if (!IsInsideUploadsDirectory(deletionTarget, uploadsDirectory))
            {
                _logger.LogWarning(
                    "Ignored deletion request outside the uploads directory.");
                return Task.CompletedTask;
            }

            if (File.Exists(deletionTarget))
            {
                File.Delete(deletionTarget);
            }
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                exception,
                "Could not remove an orphaned event image.");
        }

        // File.Delete is synchronous; Task.Run would only move the blocking work.
        return Task.CompletedTask;
    }

    private FileUploadResultDto HandleValidationFailure(string? errorMessage)
    {
        var safeErrorMessage = errorMessage ?? UnexpectedUploadError;
        _logger.LogWarning(
            "File validation failed: {ErrorMessage}",
            safeErrorMessage);
        return FileUploadResultDto.Fail(safeErrorMessage);
    }

    private string ResolveUploadsDirectory()
    {
        var webRootPath = _environment.WebRootPath ??
            Path.Combine(_environment.ContentRootPath, WebRootFolder);
        return Path.GetFullPath(Path.Combine(webRootPath, UploadsFolder));
    }

    private static string GenerateStoredFileName(string clientFileName)
    {
        var extension = Path.GetExtension(clientFileName).ToLowerInvariant();
        return $"{Guid.NewGuid()}{extension}";
    }

    private static async Task SaveFileAsync(
        IFormFile file,
        string fullPath,
        CancellationToken cancellationToken)
    {
        await using var fileStream = new FileStream(
            fullPath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            DefaultBufferSize,
            useAsync: true);
        await file.CopyToAsync(fileStream, cancellationToken);
    }

    private static string BuildPublicRelativePath(string storedFileName)
    {
        return $"/{UploadsFolder}/{storedFileName}";
    }

    private static string ResolveDeletionTarget(
        string relativePath,
        string uploadsDirectory)
    {
        var webRootPath = Directory.GetParent(uploadsDirectory)?.FullName ??
            throw new InvalidOperationException("The uploads directory has no web root.");
        var normalizedRelativePath = relativePath
            .TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            .Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar);
        return Path.GetFullPath(Path.Combine(webRootPath, normalizedRelativePath));
    }

    private static bool IsInsideUploadsDirectory(
        string candidatePath,
        string uploadsDirectory)
    {
        var uploadsPrefix = uploadsDirectory.TrimEnd(
            Path.DirectorySeparatorChar,
            Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var comparison = OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;

        return candidatePath.StartsWith(uploadsPrefix, comparison);
    }
}
