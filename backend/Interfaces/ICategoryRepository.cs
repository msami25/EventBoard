using EventBoard.Api.Models;

namespace EventBoard.Api.Interfaces;

public interface ICategoryRepository
{
    Task<IReadOnlyList<Category>> GetAllAsync(
        CancellationToken cancellationToken = default);
    Task<Category?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);
    Task<Category> AddAsync(
        Category category,
        CancellationToken cancellationToken = default);
    Task DeleteAsync(
        Category category,
        CancellationToken cancellationToken = default);
}
