using EventBoard.Api.Data;
using EventBoard.Api.Interfaces;
using EventBoard.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EventBoard.Api.Repositories;

public sealed class EventRepository : IEventRepository
{
    private readonly AppDbContext _context;

    public EventRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Event> AddAsync(
        Event @event,
        CancellationToken cancellationToken = default)
    {
        _context.Events.Add(@event);
        await _context.SaveChangesAsync(cancellationToken);
        return @event;
    }

    public async Task<IReadOnlyList<Event>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        return await _context.Events
            .AsNoTracking()
            .Include(@event => @event.Organizer)
            .Include(@event => @event.Category)
            .OrderBy(@event => @event.Date)
            .ThenBy(@event => @event.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<Event?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        return _context.Events
            .AsNoTracking()
            .Include(@event => @event.Organizer)
            .Include(@event => @event.Category)
            .SingleOrDefaultAsync(@event => @event.Id == id, cancellationToken);
    }

    public Task<Event?> GetTrackedByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        return _context.Events.SingleOrDefaultAsync(
            @event => @event.Id == id,
            cancellationToken);
    }

    public async Task DeleteAsync(
        Event @event,
        CancellationToken cancellationToken = default)
    {
        var favorites = await _context.EventFavorites
            .Where(favorite => favorite.EventId == @event.Id)
            .ToListAsync(cancellationToken);

        _context.EventFavorites.RemoveRange(favorites);
        _context.Events.Remove(@event);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _context.SaveChangesAsync(cancellationToken);
    }
}
