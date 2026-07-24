using EventBoard.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventBoard.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class ReportsController : ControllerBase
{
    private readonly EventRsvpReport _report;

    public ReportsController(EventRsvpReport report)
    {
        _report = report;
    }

    [HttpGet("rsvp-tallies")]
    [HttpGet("booking-tallies")]
    public async Task<IActionResult> GetRsvpTallies(
        DateTime startDate,
        DateTime endDate,
        CancellationToken cancellationToken)
    {
        var result = await _report.GetRsvpTalliesAsync(
            startDate,
            endDate,
            cancellationToken);

        return Ok(result);
    }
}
