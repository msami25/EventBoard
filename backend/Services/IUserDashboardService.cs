using EventBoard.Api.Dtos;

namespace EventBoard.Api.Services;

public interface IUserDashboardService
{
    Task<bool> UserExistsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MyEventResponseDto>> GetMyEventsAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MyRsvpResponseDto>> GetMyRsvpsAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}
