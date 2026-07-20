using EventBoard.Api.Dtos;
using EventBoard.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventBoard.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin/statistics")]
public sealed class AdminStatisticsController : ControllerBase
{
    private readonly IAdminStatisticsService _statisticsService;

    public AdminStatisticsController(IAdminStatisticsService statisticsService)
    {
        _statisticsService = statisticsService;
    }

    [HttpGet]
    public async Task<ActionResult<AdminStatisticsDashboardDto>> GetDashboard(
        CancellationToken cancellationToken)
    {
        return Ok(await _statisticsService.GetDashboardAsync(cancellationToken));
    }
}
