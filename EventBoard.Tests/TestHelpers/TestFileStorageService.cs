using EventBoard.Api.Dtos;
using EventBoard.Api.Interfaces;
using EventBoard.Api.Utilities;
using Microsoft.AspNetCore.Http;

namespace EventBoard.Tests.TestHelpers;

public sealed class TestFileStorageService : IFileStorageService
{
    private readonly HashSet<string> _storedPaths = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyCollection<string> StoredPaths => _storedPaths;

    public async Task<FileUploadResultDto> UploadFileAsync(
        IFormFile file,
        CancellationToken cancellationToken = default)
    {
        var validation = await FileValidator.ValidateAsync(file, cancellationToken);
        if (!validation.IsValid)
        {
            return FileUploadResultDto.Fail(validation.ErrorMessage!);
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var path = $"/uploads/{Guid.NewGuid()}{extension}";
        _storedPaths.Add(path);
        return FileUploadResultDto.Ok(path);
    }

    public Task DeleteFileAsync(string relativePath)
    {
        _storedPaths.Remove(relativePath);
        return Task.CompletedTask;
    }
}
