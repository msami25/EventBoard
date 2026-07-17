namespace EventBoard.Api.Services;

/// <summary>
/// Interface for token blacklisting on logout
/// </summary>
public interface ITokenBlacklist
{
    /// <summary>
    /// Add a token to the blacklist
    /// </summary>
    Task BlacklistTokenAsync(string token, DateTime expiresAt);

    /// <summary>
    /// Check if a token is blacklisted
    /// </summary>
    Task<bool> IsTokenBlacklistedAsync(string token);

    /// <summary>
    /// Remove expired tokens from blacklist (cleanup)
    /// </summary>
    Task CleanupExpiredTokensAsync();
}

/// <summary>
/// In-memory implementation of token blacklist with automatic cleanup
/// </summary>
public class InMemoryTokenBlacklist : ITokenBlacklist
{
    private readonly HashSet<(string token, DateTime expiresAt)> _blacklist = new();
    private readonly object _lock = new object();
    private DateTime _lastCleanup = DateTime.UtcNow;
    private readonly TimeSpan _cleanupInterval = TimeSpan.FromHours(1);

    public Task BlacklistTokenAsync(string token, DateTime expiresAt)
    {
        lock (_lock)
        {
            _blacklist.Add((token, expiresAt));
        }

        // Trigger cleanup if needed
        if (DateTime.UtcNow - _lastCleanup > _cleanupInterval)
        {
            _ = CleanupExpiredTokensAsync();
        }

        return Task.CompletedTask;
    }

    public Task<bool> IsTokenBlacklistedAsync(string token)
    {
        lock (_lock)
        {
            var isBlacklisted = _blacklist.Any(b => b.token == token && DateTime.UtcNow <= b.expiresAt);
            return Task.FromResult(isBlacklisted);
        }
    }

    public Task CleanupExpiredTokensAsync()
    {
        lock (_lock)
        {
            var now = DateTime.UtcNow;
            var expiredCount = _blacklist.Count;

            _blacklist.RemoveWhere(b => b.expiresAt < now);

            expiredCount = expiredCount - _blacklist.Count;
            _lastCleanup = now;

            if (expiredCount > 0)
            {
                // Could log cleanup stats here
            }
        }

        return Task.CompletedTask;
    }
}
