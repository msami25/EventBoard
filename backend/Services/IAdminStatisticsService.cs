using EventBoard.Api.Dtos;

namespace EventBoard.Api.Services;

public interface IAdminStatisticsService
{
    Task<AdminStatisticsDashboardDto> GetDashboardAsync(
        CancellationToken cancellationToken = default);
}
