using EventBoard.Api.Models;
using EventBoard.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventBoard.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class ReportsController : ControllerBase
{
    private readonly IReportService _reportService;

    public ReportsController(IReportService reportService)
    {
        _reportService = reportService;
    }

    [HttpGet("rsvp-tallies")]
    [HttpGet("booking-tallies")]
    public async Task<ActionResult<IReadOnlyList<EventRsvpTally>>> GetRsvpTallies(
        DateTime startDate,
        DateTime endDate,
        CancellationToken cancellationToken)
    {
        var result = await _reportService.GetRsvpTalliesAsync(
            startDate,
            endDate,
            cancellationToken);

        return Ok(result);
    }
}
