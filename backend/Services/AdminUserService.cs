using EventBoard.Api.Dtos;
using EventBoard.Api.Models;
using EventBoard.Api.Repositories;

namespace EventBoard.Api.Services;

public sealed class AdminUserService : IAdminUserService
{
    private const string AdminRole = "Admin";
    private const string UserRole = "User";
    private readonly IUserRepository _userRepository;
    private readonly IRefreshTokenRepository _refreshTokenRepository;

    public AdminUserService(
        IUserRepository userRepository,
        IRefreshTokenRepository refreshTokenRepository)
    {
        _userRepository = userRepository;
        _refreshTokenRepository = refreshTokenRepository;
    }

    public async Task<IReadOnlyList<AdminUserResponseDto>> GetUsersAsync(
        CancellationToken cancellationToken = default)
    {
        var users = await _userRepository.GetAllAsync(cancellationToken);
        return users.Select(MapUser).ToList();
    }

    public Task<AdminUserUpdateResult> UpdateRoleAsync(
        Guid userId,
        string? role,
        CancellationToken cancellationToken = default)
    {
        var normalizedRole = NormalizeRole(role);
        if (normalizedRole == null)
        {
            return Task.FromResult(new AdminUserUpdateResult(
                AdminUserUpdateOutcome.Invalid,
                Message: "Role must be User or Admin."));
        }

        return _userRepository.ExecuteInSerializableTransactionAsync(
            transactionToken => UpdateRoleCoreAsync(
                userId,
                normalizedRole,
                transactionToken),
            cancellationToken);
    }

    public Task<AdminUserUpdateResult> UpdateStatusAsync(
        Guid userId,
        bool? isDisabled,
        CancellationToken cancellationToken = default)
    {
        if (!isDisabled.HasValue)
        {
            return Task.FromResult(new AdminUserUpdateResult(
                AdminUserUpdateOutcome.Invalid,
                Message: "Account status is required."));
        }

        return _userRepository.ExecuteInSerializableTransactionAsync(
            transactionToken => UpdateStatusCoreAsync(
                userId,
                isDisabled.Value,
                transactionToken),
            cancellationToken);
    }

    private async Task<AdminUserUpdateResult> UpdateRoleCoreAsync(
        Guid userId,
        string role,
        CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetTrackedByIdAsync(userId, cancellationToken);
        if (user == null)
        {
            return new(AdminUserUpdateOutcome.NotFound);
        }

        if (user.Role == role)
        {
            return new(AdminUserUpdateOutcome.Success, MapUser(user));
        }

        if (user.Role == AdminRole && !user.IsDisabled && role != AdminRole &&
            !await _userRepository.HasAnotherEnabledAdminAsync(user.Id, cancellationToken))
        {
            return new(
                AdminUserUpdateOutcome.Conflict,
                Message: "The final enabled administrator cannot be demoted.");
        }

        user.Role = role;
        user.AuthenticationVersion++;
        await _refreshTokenRepository.MarkActiveTokensRevokedAsync(
            user.Id,
            "User role changed",
            cancellationToken);
        await _userRepository.SaveChangesAsync(cancellationToken);
        return new(AdminUserUpdateOutcome.Success, MapUser(user));
    }

    private async Task<AdminUserUpdateResult> UpdateStatusCoreAsync(
        Guid userId,
        bool isDisabled,
        CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetTrackedByIdAsync(userId, cancellationToken);
        if (user == null)
        {
            return new(AdminUserUpdateOutcome.NotFound);
        }

        if (user.IsDisabled == isDisabled)
        {
            return new(AdminUserUpdateOutcome.Success, MapUser(user));
        }

        if (isDisabled && user.Role == AdminRole && !user.IsDisabled &&
            !await _userRepository.HasAnotherEnabledAdminAsync(user.Id, cancellationToken))
        {
            return new(
                AdminUserUpdateOutcome.Conflict,
                Message: "The final enabled administrator cannot be disabled.");
        }

        user.IsDisabled = isDisabled;
        user.AuthenticationVersion++;
        await _refreshTokenRepository.MarkActiveTokensRevokedAsync(
            user.Id,
            "User account status changed",
            cancellationToken);
        await _userRepository.SaveChangesAsync(cancellationToken);
        return new(AdminUserUpdateOutcome.Success, MapUser(user));
    }

    private static string? NormalizeRole(string? role)
    {
        if (string.Equals(role?.Trim(), AdminRole, StringComparison.OrdinalIgnoreCase))
        {
            return AdminRole;
        }

        return string.Equals(role?.Trim(), UserRole, StringComparison.OrdinalIgnoreCase)
            ? UserRole
            : null;
    }

    private static AdminUserResponseDto MapUser(User user) => new()
    {
        Id = user.Id,
        UserName = user.UserName,
        Email = user.Email,
        Role = user.Role,
        IsDisabled = user.IsDisabled
    };
}
