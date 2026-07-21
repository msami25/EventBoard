using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EventBoard.Api.Dtos;
using EventBoard.Api.Interfaces;
using EventBoard.Api.Services;
using EventBoard.Api.Utilities;
using System.Security.Claims;

namespace EventBoard.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
public class EventsController : ControllerBase
{
    private readonly IEventService _eventService;
    private readonly IEventCreationService _eventCreationService;
    private readonly IFileStorageService _fileStorageService;
    private readonly IWeatherService _weatherService;
    private readonly ILogger<EventsController> _logger;

    public EventsController(
        IEventService eventService,
        IEventCreationService eventCreationService,
        IFileStorageService fileStorageService,
        IWeatherService weatherService,
        ILogger<EventsController> logger)
    {
        _eventService = eventService;
        _eventCreationService = eventCreationService;
        _fileStorageService = fileStorageService;
        _weatherService = weatherService;
        _logger = logger;
    }

    // GET: api/Events
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<EventResponseDto>>> GetEvents(
        CancellationToken cancellationToken)
    {
        return Ok(await _eventService.GetAllAsync(cancellationToken));
    }

    // GET: api/Events/5
    [HttpGet("{id}")]
    public async Task<ActionResult<EventResponseDto>> GetEvent(
        int id,
        CancellationToken cancellationToken)
    {
        var @event = await _eventService.GetByIdAsync(id, cancellationToken);
        if (@event == null)
        {
            return NotFound();
        }
        return Ok(@event);
    }

    // POST: api/Events
    [HttpPost]
    [Authorize]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(FileValidator.MaxMultipartBodyLengthBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = FileValidator.MaxMultipartBodyLengthBytes)]
    public async Task<ActionResult<EventResponseDto>> PostEvent(
        [FromForm] CreateEventRequestDto request,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            return Unauthorized();
        }

        var result = await _eventCreationService.CreateAsync(
            userId,
            request,
            cancellationToken);

        return result.Outcome switch
        {
            EventCreationOutcome.Success => CreatedAtAction(
                nameof(GetEvent),
                new { id = result.Event!.Id },
                result.Event),
            EventCreationOutcome.UserUnavailable => Unauthorized(),
            EventCreationOutcome.InvalidCategory or EventCreationOutcome.InvalidImage =>
                BadRequest(new { message = result.Message }),
            EventCreationOutcome.PersistenceFailure => StatusCode(
                StatusCodes.Status500InternalServerError,
                new { message = result.Message }),
            _ => StatusCode(StatusCodes.Status500InternalServerError)
        };
    }

    // PUT: api/Events/5
    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> PutEvent(
        int id,
        UpdateEventRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _eventService.UpdateAsync(id, request, cancellationToken);
        return result.Outcome switch
        {
            EventMutationOutcome.Success => NoContent(),
            EventMutationOutcome.NotFound => NotFound(),
            EventMutationOutcome.InvalidCategory => BadRequest(new { message = result.Message }),
            _ => StatusCode(StatusCodes.Status500InternalServerError)
        };
    }

    // DELETE: api/Events/5
    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteEvent(
        int id,
        CancellationToken cancellationToken)
    {
        return await _eventService.DeleteAsync(id, cancellationToken)
            ? NoContent()
            : NotFound();
    }

    // ───────────────────── Image Upload ─────────────────────

    /// <summary>
    /// Upload an image for a specific event. Admin only.
    /// Validates file type, size, and content signature before saving.
    /// </summary>
    [HttpPost("{id}/upload-image")]
    [Authorize(Roles = "Admin")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(FileValidator.MaxMultipartBodyLengthBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = FileValidator.MaxMultipartBodyLengthBytes)]
    public async Task<IActionResult> UploadEventImage(
        int id,
        [FromForm] UploadEventImageRequestDto request,
        CancellationToken cancellationToken)
    {
        if (request.File == null)
        {
            return BadRequest(new { message = "No file was received by the server." });
        }

        if (await _eventService.GetByIdAsync(id, cancellationToken) == null)
        {
            return NotFound(new { message = $"Event with ID {id} not found." });
        }

        // Delegate file upload to the service
        var result = await _fileStorageService.UploadFileAsync(request.File);

        if (!result.Success)
        {
            _logger.LogWarning("Image upload failed for Event {EventId}: {Error}", id, result.ErrorMessage);
            return BadRequest(new { message = result.ErrorMessage });
        }

        try
        {
            if (!await _eventService.UpdateImagePathAsync(
                    id,
                    result.FilePath!,
                    cancellationToken))
            {
                await _fileStorageService.DeleteFileAsync(result.FilePath!);
                return NotFound(new { message = $"Event with ID {id} not found." });
            }
        }
        catch
        {
            await _fileStorageService.DeleteFileAsync(result.FilePath!);
            throw;
        }

        _logger.LogInformation("Image uploaded for Event {EventId}: {ImagePath}", id, result.FilePath);

        return Ok(new
        {
            message = "Image uploaded successfully.",
            imagePath = result.FilePath
        });
    }

    // ───────────────────── Weather Integration ─────────────────────

    /// <summary>
    /// Get current weather for the event's location.
    /// Returns a graceful message if weather data is unavailable.
    /// </summary>
    [HttpGet("{id}/weather")]
    public async Task<IActionResult> GetEventWeather(
        int id,
        CancellationToken cancellationToken)
    {
        var eventLocation = await _eventService.GetLocationAsync(id, cancellationToken);
        if (!eventLocation.Found)
        {
            return NotFound(new { message = $"Event with ID {id} not found." });
        }

        if (string.IsNullOrWhiteSpace(eventLocation.Location))
        {
            return BadRequest(new { message = "This event does not have a location set." });
        }

        var weather = await _weatherService.GetWeatherAsync(eventLocation.Location);

        if (weather == null)
        {
            _logger.LogWarning("Weather data unavailable for Event {EventId}, Location: {Location}", id, eventLocation.Location);
            return Ok(new
            {
                message = "Weather information is currently unavailable.",
                eventId = id,
                location = eventLocation.Location
            });
        }

        return Ok(new
        {
            eventId = id,
            location = eventLocation.Location,
            weather
        });
    }
}
