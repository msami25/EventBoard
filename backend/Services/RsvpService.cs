using EventBoard.Api.Data;
using EventBoard.Api.Dtos;
using EventBoard.Api.Models;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EventBoard.Api.Services;

public class RsvpService : IRsvpService
{
    private readonly AppDbContext _context;

    public RsvpService(AppDbContext context)
    {
        _context = context;
    }

    public Task<bool> EventExistsAsync(
        int eventId,
        CancellationToken cancellationToken = default)
    {
        return _context.Events.AnyAsync(@event => @event.Id == eventId, cancellationToken);
    }

    public async Task<CurrentRsvpResponseDto> GetCurrentAsync(
        int eventId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var rsvp = await _context.EventRsvps
            .AsNoTracking()
            .SingleOrDefaultAsync(
                candidate => candidate.EventId == eventId && candidate.UserId == userId,
                cancellationToken);

        return new CurrentRsvpResponseDto
        {
            EventId = eventId,
            Response = rsvp?.Response,
            RespondedAt = rsvp?.RespondedAt
        };
    }

    public async Task<RsvpUpdateResponseDto> UpsertAsync(
        int eventId,
        Guid userId,
        RsvpResponse response,
        CancellationToken cancellationToken = default)
    {
        var rsvp = await _context.EventRsvps.SingleOrDefaultAsync(
            candidate => candidate.EventId == eventId && candidate.UserId == userId,
            cancellationToken);
        var isNew = rsvp == null;

        if (rsvp == null)
        {
            rsvp = new EventRsvp
            {
                EventId = eventId,
                UserId = userId,
                Response = response,
                RespondedAt = DateTime.UtcNow
            };
            _context.EventRsvps.Add(rsvp);
        }
        else
        {
            rsvp.Response = response;
            rsvp.RespondedAt = DateTime.UtcNow;
        }

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (
            isNew && IsUniqueConstraintViolation(exception))
        {
            _context.Entry(rsvp).State = EntityState.Detached;
            rsvp = await _context.EventRsvps.SingleAsync(
                candidate => candidate.EventId == eventId && candidate.UserId == userId,
                cancellationToken);
            rsvp.Response = response;
            rsvp.RespondedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);
        }

        return new RsvpUpdateResponseDto
        {
            Rsvp = MapRsvp(rsvp),
            Counts = await GetCountsAsync(eventId, cancellationToken)
        };
    }

    public async Task<RsvpCountsResponseDto> GetCountsAsync(
        int eventId,
        CancellationToken cancellationToken = default)
    {
        var counts = await _context.EventRsvps
            .Where(rsvp => rsvp.EventId == eventId)
            .GroupBy(rsvp => rsvp.Response)
            .Select(group => new { Response = group.Key, Count = group.Count() })
            .ToDictionaryAsync(item => item.Response, item => item.Count, cancellationToken);

        return new RsvpCountsResponseDto
        {
            YesCount = counts.GetValueOrDefault(RsvpResponse.Yes),
            MaybeCount = counts.GetValueOrDefault(RsvpResponse.Maybe),
            NoCount = counts.GetValueOrDefault(RsvpResponse.No)
        };
    }

    public async Task<IReadOnlyList<AdminRsvpResponseDto>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        return await (
            from rsvp in _context.EventRsvps.AsNoTracking()
            join @event in _context.Events.AsNoTracking()
                on rsvp.EventId equals @event.Id into events
            from @event in events.DefaultIfEmpty()
            join user in _context.Users.AsNoTracking()
                on rsvp.UserId equals user.Id into users
            from user in users.DefaultIfEmpty()
            orderby rsvp.RespondedAt descending
            select new AdminRsvpResponseDto
            {
                Id = rsvp.Id,
                EventId = rsvp.EventId,
                EventTitle = @event == null ? null : @event.Title,
                UserId = rsvp.UserId,
                UserName = user == null ? null : user.UserName,
                UserEmail = user == null ? null : user.Email,
                RespondedAt = rsvp.RespondedAt,
                Response = rsvp.Response
            }).ToListAsync(cancellationToken);
    }

    private static RsvpResponseDto MapRsvp(EventRsvp rsvp) => new()
    {
        EventId = rsvp.EventId,
        Response = rsvp.Response,
        RespondedAt = rsvp.RespondedAt
    };

    private static bool IsUniqueConstraintViolation(DbUpdateException exception)
    {
        return exception.InnerException is SqlException { Number: 2601 or 2627 };
    }
}
