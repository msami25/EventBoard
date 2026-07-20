using System.Data;
using EventBoard.Api.Data;
using EventBoard.Api.Dtos;
using EventBoard.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EventBoard.Api.Services;

public sealed class AdminUserService : IAdminUserService
{
    private const string AdminRole = "Admin";
    private const string UserRole = "User";
    private readonly AppDbContext _context;

    public AdminUserService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<AdminUserResponseDto>> GetUsersAsync(
        CancellationToken cancellationToken = default)
    {
        return await _context.Users
            .AsNoTracking()
            .OrderBy(user => user.UserName)
            .ThenBy(user => user.Email)
            .Select(user => new AdminUserResponseDto
            {
                Id = user.Id,
                UserName = user.UserName,
                Email = user.Email,
                Role = user.Role,
                IsDisabled = user.IsDisabled
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<AdminUserUpdateResult> UpdateRoleAsync(
        Guid userId,
        string? role,
        CancellationToken cancellationToken = default)
    {
        var normalizedRole = NormalizeRole(role);
        if (normalizedRole == null)
        {
            return new(AdminUserUpdateOutcome.Invalid, Message: "Role must be User or Admin.");
        }

        await using var transaction = _context.Database.IsRelational()
            ? await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken)
            : null;

        var user = await _context.Users.SingleOrDefaultAsync(
            candidate => candidate.Id == userId,
            cancellationToken);
        if (user == null)
        {
            return new(AdminUserUpdateOutcome.NotFound);
        }

        if (user.Role == normalizedRole)
        {
            return new(AdminUserUpdateOutcome.Success, MapUser(user));
        }

        if (user.Role == AdminRole && !user.IsDisabled && normalizedRole != AdminRole &&
            !await HasAnotherEnabledAdminAsync(user.Id, cancellationToken))
        {
            return new(
                AdminUserUpdateOutcome.Conflict,
                Message: "The final enabled administrator cannot be demoted.");
        }

        user.Role = normalizedRole;
        user.AuthenticationVersion++;
        await RevokeActiveRefreshTokensAsync(user.Id, "User role changed", cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        if (transaction != null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return new(AdminUserUpdateOutcome.Success, MapUser(user));
    }

    public async Task<AdminUserUpdateResult> UpdateStatusAsync(
        Guid userId,
        bool? isDisabled,
        CancellationToken cancellationToken = default)
    {
        if (!isDisabled.HasValue)
        {
            return new(AdminUserUpdateOutcome.Invalid, Message: "Account status is required.");
        }

        await using var transaction = _context.Database.IsRelational()
            ? await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken)
            : null;

        var user = await _context.Users.SingleOrDefaultAsync(
            candidate => candidate.Id == userId,
            cancellationToken);
        if (user == null)
        {
            return new(AdminUserUpdateOutcome.NotFound);
        }

        if (user.IsDisabled == isDisabled.Value)
        {
            return new(AdminUserUpdateOutcome.Success, MapUser(user));
        }

        if (isDisabled.Value && user.Role == AdminRole && !user.IsDisabled &&
            !await HasAnotherEnabledAdminAsync(user.Id, cancellationToken))
        {
            return new(
                AdminUserUpdateOutcome.Conflict,
                Message: "The final enabled administrator cannot be disabled.");
        }

        user.IsDisabled = isDisabled.Value;
        user.AuthenticationVersion++;
        await RevokeActiveRefreshTokensAsync(user.Id, "User account status changed", cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        if (transaction != null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return new(AdminUserUpdateOutcome.Success, MapUser(user));
    }

    private Task<bool> HasAnotherEnabledAdminAsync(
        Guid excludedUserId,
        CancellationToken cancellationToken)
    {
        return _context.Users.AnyAsync(
            user => user.Id != excludedUserId &&
                    user.Role == AdminRole &&
                    !user.IsDisabled,
            cancellationToken);
    }

    private async Task RevokeActiveRefreshTokensAsync(
        Guid userId,
        string reason,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var tokens = await _context.RefreshTokens
            .Where(token => token.UserId == userId &&
                            token.RevokedAt == null &&
                            token.ExpiresAt > now)
            .ToListAsync(cancellationToken);

        foreach (var token in tokens)
        {
            token.RevokedAt = now;
            token.RevokeReason = reason;
        }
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
