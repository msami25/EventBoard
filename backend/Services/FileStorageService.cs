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
}
