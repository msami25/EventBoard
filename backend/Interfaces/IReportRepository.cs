using EventBoard.Api.Models;

namespace EventBoard.Api.Interfaces;

public interface IReportRepository
{
    Task<IReadOnlyList<EventRsvpTally>> GetRsvpTalliesAsync(
        DateTime startDate,
        DateTime endDate,
        CancellationToken cancellationToken = default);
}
