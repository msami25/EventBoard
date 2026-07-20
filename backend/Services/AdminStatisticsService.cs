using EventBoard.Api.Data;
using EventBoard.Api.Dtos;
using EventBoard.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EventBoard.Api.Services;

public sealed class AdminStatisticsService : IAdminStatisticsService
{
    private const int ActivityLimit = 5;
    private readonly AppDbContext _context;

    public AdminStatisticsService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<AdminStatisticsDashboardDto> GetDashboardAsync(
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        var users = await _context.Users
            .AsNoTracking()
            .GroupBy(_ => 1)
            .Select(group => new UserStatisticsDto
            {
                Total = group.Count(),
                Administrators = group.Count(user => user.Role == "Admin"),
                Active = group.Count(user => !user.IsDisabled),
                Disabled = group.Count(user => user.IsDisabled)
            })
            .SingleOrDefaultAsync(cancellationToken) ?? new UserStatisticsDto();

        var events = await _context.Events
            .AsNoTracking()
            .GroupBy(_ => 1)
            .Select(group => new EventStatisticsDto
            {
                Total = group.Count(),
                Upcoming = group.Count(@event => @event.Date >= now),
                Past = group.Count(@event => @event.Date < now)
            })
            .SingleOrDefaultAsync(cancellationToken) ?? new EventStatisticsDto();

        var rsvps = await _context.EventRsvps
            .AsNoTracking()
            .GroupBy(_ => 1)
            .Select(group => new RsvpStatisticsDto
            {
                Total = group.Count(),
                Yes = group.Count(rsvp => rsvp.Response == RsvpResponse.Yes),
                Maybe = group.Count(rsvp => rsvp.Response == RsvpResponse.Maybe),
                No = group.Count(rsvp => rsvp.Response == RsvpResponse.No)
            })
            .SingleOrDefaultAsync(cancellationToken) ?? new RsvpStatisticsDto();

        var recentRsvps = await (
            from rsvp in _context.EventRsvps.AsNoTracking()
            join @event in _context.Events.AsNoTracking()
                on rsvp.EventId equals @event.Id into eventMatches
            from @event in eventMatches.DefaultIfEmpty()
            join user in _context.Users.AsNoTracking()
                on rsvp.UserId equals user.Id into userMatches
            from user in userMatches.DefaultIfEmpty()
            orderby rsvp.RespondedAt descending
            select new RecentRsvpActivityDto
            {
                EventId = rsvp.EventId,
                EventTitle = @event == null ? "Deleted event" : @event.Title,
                UserDisplayName = user == null
                    ? "Unknown user"
                    : string.IsNullOrWhiteSpace(user.UserName)
                        ? "Registered user"
                        : user.UserName,
                Response = rsvp.Response,
                RespondedAt = rsvp.RespondedAt
            })
            .Take(ActivityLimit)
            .ToListAsync(cancellationToken);

        var upcomingEvents = await _context.Events
            .AsNoTracking()
            .Where(@event => @event.Date >= now)
            .OrderBy(@event => @event.Date)
            .ThenBy(@event => @event.Id)
            .Take(ActivityLimit)
            .Select(@event => new UpcomingEventActivityDto
            {
                EventId = @event.Id,
                Title = @event.Title,
                Date = @event.Date,
                Location = @event.Location
            })
            .ToListAsync(cancellationToken);

        return new AdminStatisticsDashboardDto
        {
            Users = users,
            Events = events,
            Rsvps = rsvps,
            RecentActivity = new RecentActivityDto
            {
                RecentRsvps = recentRsvps,
                UpcomingEvents = upcomingEvents
            }
        };
    }
}
