using EventBoard.Api.Dtos;

namespace EventBoard.Api.Services;

public interface IEventService
{
    Task<IReadOnlyList<EventResponseDto>> GetAllAsync(
        CancellationToken cancellationToken = default);
    Task<EventResponseDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);
    Task<EventMutationResult> UpdateAsync(
        int id,
        UpdateEventRequestDto request,
        CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default);
    Task<EventLocationResult> GetLocationAsync(
        int id,
        CancellationToken cancellationToken = default);
    Task<bool> UpdateImagePathAsync(
        int id,
        string imagePath,
        CancellationToken cancellationToken = default);
}

public enum EventMutationOutcome
{
    Success,
    NotFound,
    InvalidCategory
}

public sealed record EventMutationResult(
    EventMutationOutcome Outcome,
    string? Message = null);

public sealed record EventLocationResult(bool Found, string? Location = null);
