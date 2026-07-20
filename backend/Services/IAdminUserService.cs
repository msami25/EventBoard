using EventBoard.Api.Dtos;

namespace EventBoard.Api.Services;

public interface IAdminUserService
{
    Task<IReadOnlyList<AdminUserResponseDto>> GetUsersAsync(
        CancellationToken cancellationToken = default);
    Task<AdminUserUpdateResult> UpdateRoleAsync(
        Guid userId,
        string? role,
        CancellationToken cancellationToken = default);
    Task<AdminUserUpdateResult> UpdateStatusAsync(
        Guid userId,
        bool? isDisabled,
        CancellationToken cancellationToken = default);
}

public enum AdminUserUpdateOutcome
{
    Success,
    NotFound,
    Invalid,
    Conflict
}

public sealed record AdminUserUpdateResult(
    AdminUserUpdateOutcome Outcome,
    AdminUserResponseDto? User = null,
    string? Message = null);
