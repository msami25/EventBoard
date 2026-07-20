using System.ComponentModel.DataAnnotations;

namespace EventBoard.Api.Dtos;

public sealed class CreateEventRequestDto : IValidatableObject
{
    [Required]
    [StringLength(200)]
    public string? Title { get; init; }

    [Required]
    [StringLength(1000)]
    public string? Description { get; init; }

    [Required]
    public DateTimeOffset? Date { get; init; }

    [Required]
    [StringLength(200)]
    public string? Location { get; init; }

    [Range(1, int.MaxValue)]
    public int CategoryId { get; init; }

    [Required]
    public IFormFile? Image { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Title))
        {
            yield return new ValidationResult(
                "Title cannot be empty or whitespace.",
                new[] { nameof(Title) });
        }

        if (string.IsNullOrWhiteSpace(Description))
        {
            yield return new ValidationResult(
                "Description cannot be empty or whitespace.",
                new[] { nameof(Description) });
        }

        if (string.IsNullOrWhiteSpace(Location))
        {
            yield return new ValidationResult(
                "Location cannot be empty or whitespace.",
                new[] { nameof(Location) });
        }

        if (Date.HasValue && Date.Value <= DateTimeOffset.UtcNow)
        {
            yield return new ValidationResult(
                "Event date must be in the future.",
                new[] { nameof(Date) });
        }
    }
}
