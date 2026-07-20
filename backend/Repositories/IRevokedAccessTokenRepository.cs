namespace EventBoard.Api.Repositories;

public interface IRevokedAccessTokenRepository
{
    Task RevokeAsync(
        string jwtId,
        DateTime expiresAt,
        CancellationToken cancellationToken = default);

    Task<bool> IsRevokedAsync(
        string jwtId,
        CancellationToken cancellationToken = default);

    Task<int> DeleteExpiredAsync(
        DateTime utcNow,
        CancellationToken cancellationToken = default);
}
