using EventBoard.Api.Dtos;
using EventBoard.Api.Models;

namespace EventBoard.Api.Services;

public interface IRsvpService
{
    Task<bool> EventExistsAsync(int eventId, CancellationToken cancellationToken = default);
    Task<CurrentRsvpResponseDto> GetCurrentAsync(
        int eventId,
        Guid userId,
        CancellationToken cancellationToken = default);
    Task<RsvpUpdateResponseDto> UpsertAsync(
        int eventId,
        Guid userId,
        RsvpResponse response,
        CancellationToken cancellationToken = default);
    Task<RsvpCountsResponseDto> GetCountsAsync(
        int eventId,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AdminRsvpResponseDto>> GetAllAsync(
        CancellationToken cancellationToken = default);
}
