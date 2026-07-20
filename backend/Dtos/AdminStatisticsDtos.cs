using EventBoard.Api.Models;

namespace EventBoard.Api.Dtos;

public sealed class AdminStatisticsDashboardDto
{
    public required UserStatisticsDto Users { get; init; }
    public required EventStatisticsDto Events { get; init; }
    public required RsvpStatisticsDto Rsvps { get; init; }
    public required RecentActivityDto RecentActivity { get; init; }
}

public sealed class UserStatisticsDto
{
    public int Total { get; init; }
    public int Administrators { get; init; }
    public int Active { get; init; }
    public int Disabled { get; init; }
}

public sealed class EventStatisticsDto
{
    public int Total { get; init; }
    public int Upcoming { get; init; }
    public int Past { get; init; }
}

public sealed class RsvpStatisticsDto
{
    public int Total { get; init; }
    public int Yes { get; init; }
    public int Maybe { get; init; }
    public int No { get; init; }
}

public sealed class RecentActivityDto
{
    public required IReadOnlyList<RecentRsvpActivityDto> RecentRsvps { get; init; }
    public required IReadOnlyList<UpcomingEventActivityDto> UpcomingEvents { get; init; }
}

public sealed class RecentRsvpActivityDto
{
    public int EventId { get; init; }
    public required string EventTitle { get; init; }
    public required string UserDisplayName { get; init; }
    public RsvpResponse Response { get; init; }
    public DateTime RespondedAt { get; init; }
}

public sealed class UpcomingEventActivityDto
{
    public int EventId { get; init; }
    public required string Title { get; init; }
    public DateTime Date { get; init; }
    public string? Location { get; init; }
}
