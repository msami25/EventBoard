using EventBoard.Api.Models;

namespace EventBoard.Api.Repositories;

public interface IUserRepository
{
    Task AddUserAsync(User user);
    Task<User?> GetByEmailAsync(string email);
    Task<bool> UserExistsAsync(string email);
    Task<User?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<User>> GetAllAsync(
        CancellationToken cancellationToken = default);
    Task<User?> GetTrackedByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);
    Task<bool> HasAnotherEnabledAdminAsync(
        Guid excludedUserId,
        CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
    Task<T> ExecuteInSerializableTransactionAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken = default);
}
