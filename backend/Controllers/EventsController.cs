using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EventBoard.Api.Data;
using EventBoard.Api.Dtos;
using EventBoard.Api.Interfaces;
using EventBoard.Api.Models;
using EventBoard.Api.Services;
using System.Security.Claims;

namespace EventBoard.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
public class EventsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IEventCreationService _eventCreationService;
    private readonly IFileStorageService _fileStorageService;
    private readonly IWeatherService _weatherService;
    private readonly ILogger<EventsController> _logger;

    public EventsController(
        AppDbContext context,
        IEventCreationService eventCreationService,
        IFileStorageService fileStorageService,
        IWeatherService weatherService,
        ILogger<EventsController> logger)
    {
        _context = context;
        _eventCreationService = eventCreationService;
        _fileStorageService = fileStorageService;
        _weatherService = weatherService;
        _logger = logger;
    }

    // GET: api/Events
    [HttpGet]
    public async Task<ActionResult<IEnumerable<EventResponseDto>>> GetEvents()
    {
        var events = await _context.Events
            .Include(e => e.Organizer)
            .Include(e => e.Category)
            .ToListAsync();
        return Ok(events.Select(EventResponseDto.FromEntity));
    }

    // GET: api/Events/detailed
    [HttpGet("detailed")]
    public async Task<ActionResult<DetailedEventListResponseDto>> GetDetailedEvents(
        [FromQuery] int? categoryId,
        [FromQuery] DateTime? from,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is < 1 or > 200)
        {
            return BadRequest(new
            {
                message = "Page must be at least 1 and pageSize must be between 1 and 200."
            });
        }

        var query = _context.Events.AsNoTracking();

        if (categoryId.HasValue)
        {
            query = query.Where(@event => @event.CategoryId == categoryId.Value);
        }

        if (from.HasValue)
        {
            query = query.Where(@event => @event.Date >= from.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchTerm = search.Trim();
            query = query.Where(@event => @event.Title.Contains(searchTerm));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(@event => @event.Date)
            .ThenBy(@event => @event.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(@event => new DetailedEventResponseDto
            {
                Id = @event.Id,
                Title = @event.Title,
                Date = @event.Date,
                Location = @event.Location,
                CategoryId = @event.CategoryId,
                CategoryName = @event.Category == null
                    ? string.Empty
                    : @event.Category.Name,
                OrganizerId = @event.OrganizerId,
                OrganizerName = @event.Organizer == null
                    ? string.Empty
                    : @event.Organizer.UserName,
                YesCount = @event.EventRsvps.Count(
                    rsvp => rsvp.Response == RsvpResponse.Yes),
                MaybeCount = @event.EventRsvps.Count(
                    rsvp => rsvp.Response == RsvpResponse.Maybe),
                NoCount = @event.EventRsvps.Count(
                    rsvp => rsvp.Response == RsvpResponse.No)
            })
            .ToListAsync(cancellationToken);

        return Ok(new DetailedEventListResponseDto
        {
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            Items = items
        });
    }

    // GET: api/Events/5
    [HttpGet("{id}")]
    public async Task<ActionResult<EventResponseDto>> GetEvent(int id)
    {
        var @event = await _context.Events
            .Include(e => e.Organizer)
            .Include(e => e.Category)
            .FirstOrDefaultAsync(e => e.Id == id);
        if (@event == null)
        {
            return NotFound();
        }
        return Ok(EventResponseDto.FromEntity(@event));
    }

    // POST: api/Events
    [HttpPost]
    [Authorize]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(6_291_456)]
    [RequestFormLimits(MultipartBodyLengthLimit = 6_291_456)]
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
    public async Task<IActionResult> PutEvent(int id, Event @event)
    {
        if (id != @event.Id)
        {
            return BadRequest("ID mismatch");
        }

        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        _context.Entry(@event).State = EntityState.Modified;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException) when (!_context.Events.Any(e => e.Id == id))
        {
            return NotFound();
        }

        return NoContent();
    }

    // DELETE: api/Events/5
    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteEvent(int id)
    {
        var @event = await _context.Events.FindAsync(id);
        if (@event == null)
        {
            return NotFound();
        }

        // Manually delete EventFavorites to prevent foreign key constraint violations
        // because the relationship has OnDelete(DeleteBehavior.NoAction) in EF Core.
        var favorites = await _context.EventFavorites.Where(f => f.EventId == id).ToListAsync();
        if (favorites.Any())
        {
            _context.EventFavorites.RemoveRange(favorites);
        }

        _context.Events.Remove(@event);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    // ───────────────────── Image Upload ─────────────────────

    /// <summary>
    /// Upload an image for a specific event. Admin only.
    /// Validates file type, size, and content signature before saving.
    /// </summary>
    [HttpPost("{id}/upload-image")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UploadEventImage(int id, [FromForm] IFormFile? file)
    {
        if (file == null)
        {
            return BadRequest(new { message = "No file was received by the server." });
        }

        // Find the event
        var @event = await _context.Events.FindAsync(id);
        if (@event == null)
        {
            return NotFound(new { message = $"Event with ID {id} not found." });
        }

        // Delegate file upload to the service
        var result = await _fileStorageService.UploadFileAsync(file);

        if (!result.Success)
        {
            _logger.LogWarning("Image upload failed for Event {EventId}: {Error}", id, result.ErrorMessage);
            return BadRequest(new { message = result.ErrorMessage });
        }

        // Update the event's ImagePath
        @event.ImagePath = result.FilePath;
        await _context.SaveChangesAsync();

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
    public async Task<IActionResult> GetEventWeather(int id)
    {
        var @event = await _context.Events.FindAsync(id);
        if (@event == null)
        {
            return NotFound(new { message = $"Event with ID {id} not found." });
        }

        if (string.IsNullOrWhiteSpace(@event.Location))
        {
            return BadRequest(new { message = "This event does not have a location set." });
        }

        var weather = await _weatherService.GetWeatherAsync(@event.Location);

        if (weather == null)
        {
            _logger.LogWarning("Weather data unavailable for Event {EventId}, Location: {Location}", id, @event.Location);
            return Ok(new
            {
                message = "Weather information is currently unavailable.",
                eventId = id,
                location = @event.Location
            });
        }

        return Ok(new
        {
            eventId = id,
            location = @event.Location,
            weather
        });
    }
}
