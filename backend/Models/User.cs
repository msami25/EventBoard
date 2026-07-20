using System.ComponentModel.DataAnnotations;

namespace EventBoard.Api.Models;

public class User
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    [MaxLength(100)]
    public string UserName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MaxLength(255)]
    public string PasswordHash { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string Role { get; set; } = "User";

    public bool IsDisabled { get; set; }

    public int AuthenticationVersion { get; set; }

    // Navigation properties
    public ICollection<Event> OrganizedEvents { get; set; } = new List<Event>();
    public ICollection<EventRsvp> EventRsvps { get; set; } = new List<EventRsvp>();
    public ICollection<EventFavorite> EventFavorites { get; set; } = new List<EventFavorite>();
}
