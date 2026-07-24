using EventBoard.Api.Data;
using EventBoard.Api.Dtos;
using EventBoard.Api.Interfaces;
using EventBoard.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EventBoard.Api.Services;

public sealed class EventCreationService : IEventCreationService
{
    private readonly AppDbContext _context;
    private readonly IFileStorageService _fileStorageService;
    private readonly ILogger<EventCreationService> _logger;

    public EventCreationService(
        AppDbContext context,
        IFileStorageService fileStorageService,
        ILogger<EventCreationService> logger)
    {
        _context = context;
        _fileStorageService = fileStorageService;
        _logger = logger;
    }

    public async Task<EventCreationResult> CreateAsync(
        Guid userId,
        CreateEventRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var user = await _context.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(
                candidate => candidate.Id == userId && !candidate.IsDisabled,
                cancellationToken);
        if (user == null)
        {
            return new EventCreationResult(EventCreationOutcome.UserUnavailable);
        }

        var category = await _context.Categories
            .AsNoTracking()
            .SingleOrDefaultAsync(
                candidate => candidate.Id == request.CategoryId,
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
            _context.Events.Add(@event);
            await _context.SaveChangesAsync(cancellationToken);
            _logger.LogInformation(
                "Event {EventId} created in category {CategoryId}.",
                @event.Id,
                @event.CategoryId);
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
