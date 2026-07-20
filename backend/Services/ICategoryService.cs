using EventBoard.Api.Dtos;

namespace EventBoard.Api.Services;

public interface ICategoryService
{
    Task<IReadOnlyList<CategoryResponseDto>> GetAllAsync(
        CancellationToken cancellationToken = default);
    Task<CategoryResponseDto> CreateAsync(
        CreateCategoryRequestDto request,
        CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default);
}
