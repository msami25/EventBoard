namespace EventBoard.Api.Dtos;

/// <summary>
/// Result DTO returned by the file storage service after an upload attempt
/// </summary>
public class FileUploadResultDto
{
    public bool Success { get; set; }
    public string? FilePath { get; set; }
    public string? ErrorMessage { get; set; }

    public static FileUploadResultDto Ok(string filePath) => new()
    {
        Success = true,
        FilePath = filePath
    };

    public static FileUploadResultDto Fail(string errorMessage) => new()
    {
        Success = false,
        ErrorMessage = errorMessage
    };
}
