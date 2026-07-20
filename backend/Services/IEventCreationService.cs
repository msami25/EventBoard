using EventBoard.Api.Dtos;

namespace EventBoard.Api.Services;

public interface IEventCreationService
{
    Task<EventCreationResult> CreateAsync(
        Guid userId,
        CreateEventRequestDto request,
        CancellationToken cancellationToken = default);
}

public enum EventCreationOutcome
{
    Success,
    UserUnavailable,
    InvalidCategory,
    InvalidImage,
    PersistenceFailure
}

public sealed record EventCreationResult(
    EventCreationOutcome Outcome,
    EventResponseDto? Event = null,
    string? Message = null);
