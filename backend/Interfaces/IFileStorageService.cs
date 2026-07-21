using EventBoard.Api.Dtos;

namespace EventBoard.Api.Interfaces;

/// <summary>
/// Handles secure file upload: validation, GUID naming, and storage
/// </summary>
public interface IFileStorageService
{
    /// <summary>
    /// Validates and saves the uploaded file to wwwroot/uploads.
    /// Returns a result DTO with the relative path on success or an error message on failure.
    /// </summary>
    Task<FileUploadResultDto> UploadFileAsync(
        IFormFile file,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a previously generated upload path when a later operation fails.
    /// Paths outside the upload directory are ignored.
    /// </summary>
    Task DeleteFileAsync(string relativePath);
}
