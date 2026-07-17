using System.ComponentModel.DataAnnotations;

namespace EventBoard.Api.Models;

public class Event
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Description { get; set; }

    [Required]
    public DateTime Date { get; set; }

    [MaxLength(200)]
    public string? Location { get; set; }

    [MaxLength(500)]
    public string? ImagePath { get; set; }

    public int CategoryId { get; set; }

    public Guid OrganizerId { get; set; }

    // Navigation properties
    public Category? Category { get; set; }
    public User? Organizer { get; set; }
    public ICollection<EventBooking> EventBookings { get; set; } = new List<EventBooking>();
    public ICollection<EventFavorite> EventFavorites { get; set; } = new List<EventFavorite>();
}