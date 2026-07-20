using EventBoard.Api.Data;
using EventBoard.Api.Interfaces;
using EventBoard.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EventBoard.Api.Repositories;

public sealed class ReportRepository : IReportRepository
{
    private readonly AppDbContext _context;

    public ReportRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<EventRsvpTally>> GetRsvpTalliesAsync(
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
                    rsvp.RespondedAt >= startDate && rsvp.RespondedAt <= endDate)
            })
            .OrderByDescending(tally => tally.RsvpCount)
            .ThenBy(tally => tally.EventId)
            .ToListAsync(cancellationToken);
    }
}
