using EventBoard.Api.Interfaces;
using EventBoard.Api.Models;

namespace EventBoard.Api.Services;

public sealed class ReportService : IReportService
{
    private readonly IReportRepository _reportRepository;

    public ReportService(IReportRepository reportRepository)
    {
        _reportRepository = reportRepository;
    }

    public Task<IReadOnlyList<EventRsvpTally>> GetRsvpTalliesAsync(
        DateTime startDate,
        DateTime endDate,
        CancellationToken cancellationToken = default)
    {
        return _reportRepository.GetRsvpTalliesAsync(
            startDate,
            endDate,
            cancellationToken);
    }
}
