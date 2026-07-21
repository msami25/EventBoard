# Original FileStorageService Baseline

- Original branch: `feature/gate-phase-8-documentation-evidence`
- Baseline commit: `769eb9b0b984042ae49eb22d523342503de66301`
- Original source path: `backend/Services/FileStorageService.cs`
- Baseline date: 2026-07-21
- Build command: `dotnet build backend/EventBoard.Api.csproj`
- Test command: `dotnet test EventBoard.Tests/EventBoard.Tests.csproj`
- Build result: Passed; 0 warnings, 0 errors.
- Test result: Passed; 88 passed, 0 failed, 0 skipped. Four pre-existing
  nullable warnings were emitted from unrelated test files.

Git history is the authoritative record of the original implementation. This
copy exists to make the assignment's before/after review convenient without
placing a duplicate `.cs` file in a compiled project.

```csharp
using EventBoard.Api.Dtos;
using EventBoard.Api.Interfaces;
using EventBoard.Api.Utilities;

namespace EventBoard.Api.Services;

/// <summary>
/// Handles secure file upload: validates files, generates GUID filenames, and saves to wwwroot/uploads
/// </summary>
public class FileStorageService : IFileStorageService
{
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<FileStorageService> _logger;
    private const string UploadsFolder = "uploads";

    public FileStorageService(IWebHostEnvironment environment, ILogger<FileStorageService> logger)
    {
        _environment = environment;
        _logger = logger;
    }

    public async Task<FileUploadResultDto> UploadFileAsync(IFormFile file)
    {
        try
        {
            // 1. Validate the file (extension, content type, size, magic bytes)
            var (isValid, errorMessage) = await FileValidator.ValidateAsync(file);
            if (!isValid)
            {
                _logger.LogWarning("File validation failed: {ErrorMessage}", errorMessage);
                return FileUploadResultDto.Fail(errorMessage!);
            }

            // 2. Ensure the uploads directory exists
            var webRootPath = _environment.WebRootPath ?? Path.Combine(_environment.ContentRootPath, "wwwroot");
            var uploadsPath = Path.Combine(webRootPath, UploadsFolder);
            Directory.CreateDirectory(uploadsPath);

            // 3. Generate a GUID-based filename (never trust the original filename)
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            var guidFileName = $"{Guid.NewGuid()}{extension}";
            var fullPath = Path.Combine(uploadsPath, guidFileName);

            // 4. Save the file asynchronously
            await using var fileStream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None, 4096, useAsync: true);
            await file.CopyToAsync(fileStream);

            // 5. Return the relative path
            var relativePath = $"/{UploadsFolder}/{guidFileName}";
            _logger.LogInformation("File uploaded successfully: {RelativePath}", relativePath);

            return FileUploadResultDto.Ok(relativePath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during file upload");
            return FileUploadResultDto.Fail("An unexpected error occurred during file upload.");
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
            var webRootPath = _environment.WebRootPath ??
                Path.Combine(_environment.ContentRootPath, "wwwroot");
            var uploadsPath = Path.GetFullPath(Path.Combine(webRootPath, UploadsFolder));
            var uploadsPrefix = uploadsPath.TrimEnd(
                Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            var normalizedRelativePath = relativePath
                .TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                .Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar);
            var fullPath = Path.GetFullPath(Path.Combine(webRootPath, normalizedRelativePath));

            if (!fullPath.StartsWith(uploadsPrefix, StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogWarning("Ignored deletion request outside the uploads directory.");
                return Task.CompletedTask;
            }

            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Could not remove an orphaned event image.");
        }

        return Task.CompletedTask;
    }
}
```

View the authoritative original at any time with:

```powershell
git show 769eb9b0b984042ae49eb22d523342503de66301:backend/Services/FileStorageService.cs
```
