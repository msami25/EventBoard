using EventBoard.Api.Dtos;
using EventBoard.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventBoard.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin/users")]
public sealed class AdminUsersController : ControllerBase
{
    private readonly IAdminUserService _adminUserService;

    public AdminUsersController(IAdminUserService adminUserService)
    {
        _adminUserService = adminUserService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AdminUserResponseDto>>> GetUsers(
        CancellationToken cancellationToken)
    {
        return Ok(await _adminUserService.GetUsersAsync(cancellationToken));
    }

    [HttpPatch("{id:guid}/role")]
    public async Task<ActionResult<AdminUserResponseDto>> UpdateRole(
        Guid id,
        [FromBody] UpdateUserRoleRequestDto request,
        CancellationToken cancellationToken)
    {
        return ToActionResult(await _adminUserService.UpdateRoleAsync(
            id,
            request.Role,
            cancellationToken));
    }

    [HttpPatch("{id:guid}/status")]
    public async Task<ActionResult<AdminUserResponseDto>> UpdateStatus(
        Guid id,
        [FromBody] UpdateUserStatusRequestDto request,
        CancellationToken cancellationToken)
    {
        return ToActionResult(await _adminUserService.UpdateStatusAsync(
            id,
            request.IsDisabled,
            cancellationToken));
    }

    private ActionResult<AdminUserResponseDto> ToActionResult(AdminUserUpdateResult result)
    {
        return result.Outcome switch
        {
            AdminUserUpdateOutcome.Success => Ok(result.User),
            AdminUserUpdateOutcome.NotFound => NotFound(),
            AdminUserUpdateOutcome.Invalid => BadRequest(new { message = result.Message }),
            AdminUserUpdateOutcome.Conflict => Conflict(new { message = result.Message }),
            _ => StatusCode(StatusCodes.Status500InternalServerError)
        };
    }
}
