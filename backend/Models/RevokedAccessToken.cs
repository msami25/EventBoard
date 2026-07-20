using System.ComponentModel.DataAnnotations;

namespace EventBoard.Api.Models;

public sealed class RevokedAccessToken
{
    public long Id { get; set; }

    [Required]
    [MaxLength(128)]
    public string JwtId { get; set; } = string.Empty;

    public DateTime RevokedAt { get; set; } = DateTime.UtcNow;

    public DateTime ExpiresAt { get; set; }
}
