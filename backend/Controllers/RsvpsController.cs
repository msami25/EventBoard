using System.Security.Claims;
using EventBoard.Api.Dtos;
using EventBoard.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventBoard.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/events/{eventId:int}/rsvp")]
public class RsvpsController : ControllerBase
{
    private readonly IRsvpService _rsvpService;

    public RsvpsController(IRsvpService rsvpService)
    {
        _rsvpService = rsvpService;
    }

    [HttpGet]
    public async Task<ActionResult<CurrentRsvpResponseDto>> GetCurrentRsvp(
        int eventId,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        if (!await _rsvpService.EventExistsAsync(eventId, cancellationToken))
        {
            return NotFound();
        }

        return Ok(await _rsvpService.GetCurrentAsync(eventId, userId, cancellationToken));
    }

    [HttpPost]
    [HttpPut]
    public async Task<ActionResult<RsvpUpdateResponseDto>> UpsertRsvp(
        int eventId,
        [FromBody] UpsertRsvpRequestDto request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        if (!request.Response.HasValue)
        {
            return BadRequest(new { message = "An RSVP response is required." });
        }

        if (!await _rsvpService.EventExistsAsync(eventId, cancellationToken))
        {
            return NotFound();
        }

        return Ok(await _rsvpService.UpsertAsync(
            eventId,
            userId,
            request.Response.Value,
            cancellationToken));
    }

    [HttpGet("counts")]
    public async Task<ActionResult<RsvpCountsResponseDto>> GetCounts(
        int eventId,
        CancellationToken cancellationToken)
    {
        if (!await _rsvpService.EventExistsAsync(eventId, cancellationToken))
        {
            return NotFound();
        }

        return Ok(await _rsvpService.GetCountsAsync(eventId, cancellationToken));
    }

    [HttpGet("/api/rsvps")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<IReadOnlyList<AdminRsvpResponseDto>>> GetAll(
        CancellationToken cancellationToken)
    {
        return Ok(await _rsvpService.GetAllAsync(cancellationToken));
    }

    private bool TryGetUserId(out Guid userId)
    {
        return Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);
    }
}
