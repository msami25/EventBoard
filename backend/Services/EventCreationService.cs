using EventBoard.Api.Dtos;
using EventBoard.Api.Interfaces;
using EventBoard.Api.Models;
using EventBoard.Api.Repositories;

namespace EventBoard.Api.Services;

public sealed class EventCreationService : IEventCreationService
{
    private readonly IEventRepository _eventRepository;
    private readonly IUserRepository _userRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly IFileStorageService _fileStorageService;
    private readonly ILogger<EventCreationService> _logger;

    public EventCreationService(
        IEventRepository eventRepository,
        IUserRepository userRepository,
        ICategoryRepository categoryRepository,
        IFileStorageService fileStorageService,
        ILogger<EventCreationService> logger)
    {
        _eventRepository = eventRepository;
        _userRepository = userRepository;
        _categoryRepository = categoryRepository;
        _fileStorageService = fileStorageService;
        _logger = logger;
    }

    public async Task<EventCreationResult> CreateAsync(
        Guid userId,
        CreateEventRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(userId, cancellationToken);
        if (user == null || user.IsDisabled)
        {
            return new EventCreationResult(EventCreationOutcome.UserUnavailable);
        }

        var category = await _categoryRepository.GetByIdAsync(
            request.CategoryId,
            cancellationToken);
        if (category == null)
        {
            return new EventCreationResult(
                EventCreationOutcome.InvalidCategory,
                Message: "The selected category does not exist.");
        }

        if (request.Image == null)
        {
            return new EventCreationResult(
                EventCreationOutcome.InvalidImage,
                Message: "An event image is required.");
        }

        var upload = await _fileStorageService.UploadFileAsync(request.Image);
        if (!upload.Success || string.IsNullOrWhiteSpace(upload.FilePath))
        {
            return new EventCreationResult(
                EventCreationOutcome.InvalidImage,
                Message: upload.ErrorMessage ?? "The event image could not be uploaded.");
        }

        var @event = new Event
        {
            Title = request.Title!.Trim(),
            Description = request.Description!.Trim(),
            Date = request.Date!.Value.UtcDateTime,
            Location = request.Location!.Trim(),
            CategoryId = category.Id,
            OrganizerId = user.Id,
            ImagePath = upload.FilePath
        };

        try
        {
            await _eventRepository.AddAsync(@event, cancellationToken);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Event creation failed after image upload.");
            await _fileStorageService.DeleteFileAsync(upload.FilePath);
            return new EventCreationResult(
                EventCreationOutcome.PersistenceFailure,
                Message: "The event could not be created.");
        }

        return new EventCreationResult(
            EventCreationOutcome.Success,
            new EventResponseDto
            {
                Id = @event.Id,
                Title = @event.Title,
                Description = @event.Description,
                Date = @event.Date,
                Location = @event.Location,
                ImagePath = @event.ImagePath,
                CategoryId = @event.CategoryId,
                OrganizerId = @event.OrganizerId,
                Category = new CategoryResponseDto
                {
                    Id = category.Id,
                    Name = category.Name
                },
                Organizer = new UserSummaryResponseDto
                {
                    Id = user.Id,
                    UserName = user.UserName
                }
            });
    }
}
