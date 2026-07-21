using System.ComponentModel.DataAnnotations;

namespace EventBoard.Api.Dtos;

public sealed class UpdateEventRequestDto
{
    [Required]
    [StringLength(200)]
    public string? Title { get; init; }

    [StringLength(1000)]
    public string? Description { get; init; }

    public DateTime Date { get; init; }

    [StringLength(200)]
    public string? Location { get; init; }

    [Range(1, int.MaxValue)]
    public int CategoryId { get; init; }
}

public sealed class UploadEventImageRequestDto
{
    public IFormFile? File { get; init; }
}
