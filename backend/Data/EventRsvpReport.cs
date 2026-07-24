using EventBoard.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EventBoard.Api.Data;

public class EventRsvpReport
{
    private readonly AppDbContext _context;

    public EventRsvpReport(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<EventRsvpTally>> GetRsvpTalliesAsync(
        DateTime startDate,
        DateTime endDate,
        CancellationToken cancellationToken = default)
    {
        return await _context.Events
            .AsNoTracking()
            .Select(@event => new EventRsvpTally
            {
                EventId = @event.Id,
                Title = @event.Title,
                RsvpCount = @event.EventRsvps.Count(rsvp =>
                    rsvp.RespondedAt >= startDate &&
                    rsvp.RespondedAt <= endDate)
            })
            .OrderByDescending(tally => tally.RsvpCount)
            .ThenBy(tally => tally.EventId)
            .ToListAsync(cancellationToken);
    }
}
