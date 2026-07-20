using EventBoard.Api.Models;

namespace EventBoard.Api.Interfaces;

public interface IEventRepository
{
    Task<Event> AddAsync(
        Event @event,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Event>> GetAllAsync(
        CancellationToken cancellationToken = default);
    Task<Event?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);
    Task<Event?> GetTrackedByIdAsync(
        int id,
        CancellationToken cancellationToken = default);
    Task DeleteAsync(
        Event @event,
        CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
