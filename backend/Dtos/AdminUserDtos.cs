using System.ComponentModel.DataAnnotations;

namespace EventBoard.Api.Dtos;

public sealed class UpdateUserRoleRequestDto
{
    [Required]
    public string? Role { get; init; }
}

public sealed class UpdateUserStatusRequestDto
{
    [Required]
    public bool? IsDisabled { get; init; }
}
