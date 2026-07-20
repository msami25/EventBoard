using EventBoard.Api.Models;

namespace EventBoard.Api.Services;

public interface IReportService
{
    Task<IReadOnlyList<EventRsvpTally>> GetRsvpTalliesAsync(
        DateTime startDate,
        DateTime endDate,
        CancellationToken cancellationToken = default);
}
