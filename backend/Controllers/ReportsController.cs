using EventBoard.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventBoard.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class ReportsController : ControllerBase
{
    private readonly IConfiguration _configuration;

    public ReportsController(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    [HttpGet("booking-tallies")]
    public async Task<IActionResult> GetBookingTallies(
        DateTime startDate,
        DateTime endDate)
    {
        var report = new EventBookingReport();

        var result = await report.GetBookingTalliesAsync(
            _configuration.GetConnectionString("DefaultConnection")!,
            startDate,
            endDate);

        return Ok(result);
    }
}
