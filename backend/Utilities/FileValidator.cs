namespace EventBoard.Api.Utilities;

/// <summary>
/// Validates uploaded files for security: extension, content type, size, and magic byte signature
/// </summary>
public static class FileValidator
{
    private const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".gif", ".webp"
    };

    private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/png", "image/gif", "image/webp"
    };

    // Magic byte signatures for supported image formats
    private static readonly Dictionary<string, byte[][]> FileSignatures = new(StringComparer.OrdinalIgnoreCase)
    {
        { ".jpg",  new[] { new byte[] { 0xFF, 0xD8, 0xFF } } },
        { ".jpeg", new[] { new byte[] { 0xFF, 0xD8, 0xFF } } },
        { ".png",  new[] { new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A } } },
        { ".gif",  new[] { new byte[] { 0x47, 0x49, 0x46, 0x38 } } },
        { ".webp", new[] { new byte[] { 0x52, 0x49, 0x46, 0x46 } } }  // RIFF header
    };

    /// <summary>
    /// Runs all validations on the uploaded file.
    /// Returns (true, null) on success or (false, errorMessage) on failure.
    /// </summary>
    public static async Task<(bool IsValid, string? ErrorMessage)> ValidateAsync(
        IFormFile file,
        CancellationToken cancellationToken = default)
    {
        if (file == null || file.Length == 0)
        {
            return (false, "No file was provided or the file is empty.");
        }

        // 1. Validate file size
        var sizeResult = ValidateFileSize(file.Length);
        if (!sizeResult.IsValid) return sizeResult;

        // 2. Validate extension
        var extension = Path.GetExtension(file.FileName);
        var extResult = ValidateExtension(extension);
        if (!extResult.IsValid) return extResult;

        // 3. Validate content type
        var contentTypeResult = ValidateContentType(file.ContentType);
        if (!contentTypeResult.IsValid) return contentTypeResult;

        // 4. Validate file signature (magic bytes)
        using var stream = file.OpenReadStream();
        var signatureResult = await ValidateFileSignatureAsync(
            stream,
            extension,
            cancellationToken);
        if (!signatureResult.IsValid) return signatureResult;

        return (true, null);
    }

    public static (bool IsValid, string? ErrorMessage) ValidateExtension(string? extension)
    {
        if (string.IsNullOrWhiteSpace(extension) || !AllowedExtensions.Contains(extension))
        {
            return (false, $"File extension '{extension}' is not allowed. Allowed extensions: {string.Join(", ", AllowedExtensions)}.");
        }
        return (true, null);
    }

    public static (bool IsValid, string? ErrorMessage) ValidateContentType(string? contentType)
    {
        if (string.IsNullOrWhiteSpace(contentType) || !AllowedContentTypes.Contains(contentType))
        {
            return (false, $"Content type '{contentType}' is not allowed. Allowed types: {string.Join(", ", AllowedContentTypes)}.");
        }
        return (true, null);
    }

    public static (bool IsValid, string? ErrorMessage) ValidateFileSize(long fileSize)
    {
        if (fileSize > MaxFileSizeBytes)
        {
            var maxMb = MaxFileSizeBytes / (1024.0 * 1024.0);
            var actualMb = fileSize / (1024.0 * 1024.0);
            return (false, $"File size ({actualMb:F2} MB) exceeds the maximum allowed size ({maxMb:F0} MB).");
        }
        return (true, null);
    }

    public static async Task<(bool IsValid, string? ErrorMessage)> ValidateFileSignatureAsync(
        Stream fileStream,
        string extension,
        CancellationToken cancellationToken = default)
    {
        if (!FileSignatures.TryGetValue(extension, out var signatures))
        {
            return (false, $"No file signature defined for extension '{extension}'.");
        }

        // Read enough bytes to check the longest signature
        var maxLength = signatures.Max(s => s.Length);
        var headerBytes = new byte[maxLength];
        fileStream.Position = 0;
        var bytesRead = await fileStream.ReadAsync(
            headerBytes.AsMemory(0, maxLength),
            cancellationToken);
        fileStream.Position = 0; // Reset for subsequent reads

        if (bytesRead < maxLength)
        {
            return (false, "File is too small to contain a valid image header.");
        }

        // Check if any known signature matches
        var isMatch = signatures.Any(signature =>
            headerBytes.Take(signature.Length).SequenceEqual(signature));

        if (!isMatch)
        {
            return (false, "File content does not match the expected image format. The file may be corrupted or disguised.");
        }

        return (true, null);
    }
}
