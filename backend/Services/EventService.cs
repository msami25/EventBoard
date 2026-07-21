using EventBoard.Api.Dtos;
using EventBoard.Api.Interfaces;

namespace EventBoard.Api.Services;

public sealed class EventService : IEventService
{
    private readonly IEventRepository _eventRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly IFileStorageService _fileStorageService;

    public EventService(
        IEventRepository eventRepository,
        ICategoryRepository categoryRepository,
        IFileStorageService fileStorageService)
    {
        _eventRepository = eventRepository;
        _categoryRepository = categoryRepository;
        _fileStorageService = fileStorageService;
    }

    public async Task<IReadOnlyList<EventResponseDto>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        var events = await _eventRepository.GetAllAsync(cancellationToken);
        return events.Select(EventResponseDto.FromEntity).ToList();
    }

    public async Task<EventResponseDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var @event = await _eventRepository.GetByIdAsync(id, cancellationToken);
        return @event == null ? null : EventResponseDto.FromEntity(@event);
    }

    public async Task<EventMutationResult> UpdateAsync(
        int id,
        UpdateEventRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var @event = await _eventRepository.GetTrackedByIdAsync(id, cancellationToken);
        if (@event == null)
        {
            return new(EventMutationOutcome.NotFound);
        }

        if (await _categoryRepository.GetByIdAsync(request.CategoryId, cancellationToken) == null)
        {
            return new(
                EventMutationOutcome.InvalidCategory,
                "The selected category does not exist.");
        }

        @event.Title = request.Title!.Trim();
        @event.Description = request.Description?.Trim();
        @event.Date = request.Date;
        @event.Location = request.Location?.Trim();
        @event.CategoryId = request.CategoryId;
        await _eventRepository.SaveChangesAsync(cancellationToken);
        return new(EventMutationOutcome.Success);
    }

    public async Task<bool> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var @event = await _eventRepository.GetTrackedByIdAsync(id, cancellationToken);
        if (@event == null)
        {
            return false;
        }

        await _eventRepository.DeleteAsync(@event, cancellationToken);
        await _fileStorageService.DeleteFileAsync(@event.ImagePath);
        return true;
    }

    public async Task<EventLocationResult> GetLocationAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var @event = await _eventRepository.GetByIdAsync(id, cancellationToken);
        return @event == null
            ? new EventLocationResult(false)
            : new EventLocationResult(true, @event.Location);
    }

    public async Task<bool> UpdateImagePathAsync(
        int id,
        string imagePath,
        CancellationToken cancellationToken = default)
    {
        var @event = await _eventRepository.GetTrackedByIdAsync(id, cancellationToken);
        if (@event == null)
        {
            return false;
        }

        var previousImagePath = @event.ImagePath;
        @event.ImagePath = imagePath;
        await _eventRepository.SaveChangesAsync(cancellationToken);

        if (!string.Equals(previousImagePath, imagePath, StringComparison.OrdinalIgnoreCase))
        {
            await _fileStorageService.DeleteFileAsync(previousImagePath);
        }

        return true;
    }
}
