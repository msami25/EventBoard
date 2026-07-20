using EventBoard.Api.Data;
using EventBoard.Api.Dtos;
using Microsoft.EntityFrameworkCore;

namespace EventBoard.Api.Services;

public sealed class UserDashboardService : IUserDashboardService
{
    private readonly AppDbContext _context;

    public UserDashboardService(AppDbContext context)
    {
        _context = context;
    }

    public Task<bool> UserExistsAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return _context.Users
            .AsNoTracking()
            .AnyAsync(user => user.Id == userId, cancellationToken);
    }

    public async Task<IReadOnlyList<MyEventResponseDto>> GetMyEventsAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        return await _context.Events
            .AsNoTracking()
            .Where(@event => @event.OrganizerId == userId)
            .OrderBy(@event => @event.Date < now)
            .ThenBy(@event => @event.Date)
            .Select(@event => new MyEventResponseDto
            {
                EventId = @event.Id,
                Title = @event.Title,
                Description = @event.Description,
                Date = @event.Date,
                Location = @event.Location,
                Category = @event.Category == null ? null : @event.Category.Name,
                ImagePath = @event.ImagePath
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MyRsvpResponseDto>> GetMyRsvpsAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        return await _context.EventRsvps
            .AsNoTracking()
            .Where(rsvp => rsvp.UserId == userId)
            .OrderBy(rsvp => rsvp.Event!.Date < now)
            .ThenBy(rsvp => rsvp.Event!.Date)
            .Select(rsvp => new MyRsvpResponseDto
            {
                EventId = rsvp.EventId,
                Title = rsvp.Event!.Title,
                Date = rsvp.Event.Date,
                Location = rsvp.Event.Location,
                Category = rsvp.Event.Category == null ? null : rsvp.Event.Category.Name,
                ImagePath = rsvp.Event.ImagePath,
                Response = rsvp.Response
            })
            .ToListAsync(cancellationToken);
    }
}
