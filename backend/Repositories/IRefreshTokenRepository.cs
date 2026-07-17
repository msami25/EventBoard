using EventBoard.Api.Models;

namespace EventBoard.Api.Repositories;

public interface IRefreshTokenRepository
{
    Task AddRefreshTokenAsync(RefreshToken refreshToken);
    Task<RefreshToken?> GetRefreshTokenByTokenAsync(string token);
    Task<RefreshToken?> GetRefreshTokenByIdAsync(Guid id);
    Task<List<RefreshToken>> GetActiveRefreshTokensForUserAsync(Guid userId);
    Task UpdateRefreshTokenAsync(RefreshToken refreshToken);
    Task<bool> RevokeAllUserTokensAsync(Guid userId);
}
