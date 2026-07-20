using System.Security.Claims;
using EventBoard.Api.Dtos;
using EventBoard.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventBoard.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/users/me")]
public sealed class CurrentUserController : ControllerBase
{
    private readonly IUserDashboardService _dashboardService;

    public CurrentUserController(IUserDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    [HttpGet("events")]
    public async Task<ActionResult<IReadOnlyList<MyEventResponseDto>>> GetMyEvents(
        CancellationToken cancellationToken)
    {
        var userId = await GetCurrentUserIdAsync(cancellationToken);
        if (!userId.HasValue)
        {
            return Unauthorized();
        }

        return Ok(await _dashboardService.GetMyEventsAsync(userId.Value, cancellationToken));
    }

    [HttpGet("rsvps")]
    public async Task<ActionResult<IReadOnlyList<MyRsvpResponseDto>>> GetMyRsvps(
        CancellationToken cancellationToken)
    {
        var userId = await GetCurrentUserIdAsync(cancellationToken);
        if (!userId.HasValue)
        {
            return Unauthorized();
        }

        return Ok(await _dashboardService.GetMyRsvpsAsync(userId.Value, cancellationToken));
    }

    private async Task<Guid?> GetCurrentUserIdAsync(CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            return null;
        }

        return await _dashboardService.UserExistsAsync(userId, cancellationToken)
            ? userId
            : null;
    }
}
