using EventBoard.Api.Data;
using EventBoard.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EventBoard.Api.Repositories;

public sealed class RevokedAccessTokenRepository : IRevokedAccessTokenRepository
{
    private readonly AppDbContext _context;

    public RevokedAccessTokenRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task RevokeAsync(
        string jwtId,
        DateTime expiresAt,
        CancellationToken cancellationToken = default)
    {
        if (await _context.RevokedAccessTokens.AnyAsync(
                token => token.JwtId == jwtId,
                cancellationToken))
        {
            return;
        }

        _context.RevokedAccessTokens.Add(new RevokedAccessToken
        {
            JwtId = jwtId,
            ExpiresAt = expiresAt,
            RevokedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync(cancellationToken);
    }

    public Task<bool> IsRevokedAsync(
        string jwtId,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        return _context.RevokedAccessTokens
            .AsNoTracking()
            .AnyAsync(
                token => token.JwtId == jwtId && token.ExpiresAt > now,
                cancellationToken);
    }

    public async Task<int> DeleteExpiredAsync(
        DateTime utcNow,
        CancellationToken cancellationToken = default)
    {
        var expiredTokens = await _context.RevokedAccessTokens
            .Where(token => token.ExpiresAt <= utcNow)
            .ToListAsync(cancellationToken);

        if (expiredTokens.Count == 0)
        {
            return 0;
        }

        _context.RevokedAccessTokens.RemoveRange(expiredTokens);
        await _context.SaveChangesAsync(cancellationToken);
        return expiredTokens.Count;
    }
}
