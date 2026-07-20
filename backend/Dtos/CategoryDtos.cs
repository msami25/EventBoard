using System.ComponentModel.DataAnnotations;

namespace EventBoard.Api.Dtos;

public sealed class CreateCategoryRequestDto
{
    [Required]
    [StringLength(100)]
    public string? Name { get; init; }
}
